"""Integration checks against a running development API; uses only Python stdlib.

Creates local test products, accounts and orders. Use a disposable development database.
Run: python scripts/smoke-test.py
"""
import io
import json
import os
import uuid
import urllib.error
import urllib.request
import zipfile

BASE = os.environ.get('API_URL', 'http://localhost:5247/api')
checks = 0


def request(path, method='GET', body=None, token=None, expected=200):
    global checks
    headers = {'Content-Type': 'application/json'}
    if token:
        headers['Authorization'] = 'Bearer ' + token
    payload = json.dumps(body).encode() if body is not None else None
    req = urllib.request.Request(BASE + path, data=payload, method=method, headers=headers)
    try:
        with urllib.request.urlopen(req, timeout=60) as response:
            status, content, response_headers = response.status, response.read(), response.headers
    except urllib.error.HTTPError as error:
        status, content, response_headers = error.code, error.read(), error.headers
    assert status == expected, f'{method} {path}: expected {expected}, got {status}: {content[:500]!r}'
    checks += 1
    if 'application/json' in response_headers.get('Content-Type', '') or 'problem+json' in response_headers.get('Content-Type', ''):
        return json.loads(content)
    return content


request('/admin/products', expected=401)
session = request('/auth/login', 'POST', {
    'email': os.environ.get('ADMIN_EMAIL', 'admin@electroshop.local'),
    'password': os.environ.get('ADMIN_PASSWORD', 'Admin123!')})['data']
token, user_id = session['accessToken'], session['user']['id']
customer = request('/auth/register', 'POST', {
    'fullName': 'Smoke Test', 'email': f'test-{uuid.uuid4().hex}@example.test',
    'password': 'Testing123!'}, expected=201)['data']
assert customer['user']['role'] == 'Customer'
request('/admin/products', token=customer['accessToken'], expected=403)
request('/auth/me', token=token)
request('/admin/products?page=0', token=token, expected=400)
request('/admin/dashboard', token=token)
request('/admin/orders', token=token)
request('/admin/orders/999999', token=token, expected=404)
categories = request('/admin/categories', token=token)['data']
product = {'name': 'Sản phẩm kiểm thử', 'sku': 'TEST-' + uuid.uuid4().hex[:12],
           'productType': 'Component', 'basePrice': 700000, 'stockQuantity': 5,
           'categoryId': categories[0]['id'], 'specsJson': '{"ram":"16GB"}',
           'imageUrl': None, 'isActive': True}
product_id = request('/admin/products', 'POST', product, token, 201)['data']['id']
try:
    request('/admin/products', 'POST', product, token, 409)
    request('/admin/products', 'POST', {**product, 'sku': 'BAD', 'basePrice': -1}, token, 400)
    request('/admin/products', 'POST', {**product, 'sku': 'BAD', 'specsJson': '{'}, token, 400)
    request('/admin/products', 'POST', {**product, 'sku': 'BAD', 'categoryId': 999999}, token, 400)
    # Populate the public cache, then verify admin updates invalidate it immediately.
    request(f'/products/{product_id}')
    request('/products')
    request(f'/admin/products/{product_id}', 'PUT', {**product, 'name': 'Đã cập nhật'}, token)
    assert request(f'/products/{product_id}')['data']['name'] == 'Đã cập nhật'
    assert any(p['name'] == 'Đã cập nhật' for p in request('/products')['data'] if p['id'] == product_id)

    def validate(items, voucher=None, owner=user_id):
        return request('/admin/orders/validate', 'POST', {'userId': owner, 'items': items,
            'voucherCode': voucher, 'shippingMethod': 'Standard', 'paymentMethod': 'VietQr'}, token)['data']['isValid']

    item = {'productId': product_id, 'quantity': 1, 'unitPriceAfterDecorator': 1, 'addonServicesSummary': None}
    assert validate([item], 'WELCOME10')  # Uses real server price, not the supplied 1 VND.
    assert not validate([item], owner=user_id + 100000)
    assert not validate([])
    assert not validate([{**item, 'quantity': 3}, {**item, 'quantity': 3}])
    assert not validate([item], 'INVALID')
    assert not validate([{**item, 'quantity': -1}])
    # TV3 -> TV4 -> TV5: all three modules must share real orders and inventory.
    checkout = {'items': [{'productId': product_id, 'quantity': 2}], 'voucherCode': None,
                'shippingMethod': 'Standard', 'paymentMethod': 'VnPay'}
    quote = request('/checkout/preview', 'POST', checkout, customer['accessToken'])['data']
    assert quote['canPlaceOrder'] and quote['subTotal'] == 1400000
    recipient = {'fullName': 'Smoke Test', 'phone': '0901234567', 'province': 'Da Nang',
                 'district': 'Hai Chau', 'ward': 'Hoa Cuong', 'addressLine': '123 Test Street', 'note': None}
    placed = request('/checkout/place-order', 'POST', {**checkout, 'recipient': recipient,
        'expectedFinalTotal': quote['finalTotal']}, customer['accessToken'], 201)['data']
    order_id = placed['orderId']
    assert placed['payment']['isSimulated']
    assert request(f'/admin/products/{product_id}', token=token)['data']['stockQuantity'] == 5
    assert request('/checkout/last-recipient', token=customer['accessToken'])['data']['phone'] == recipient['phone']
    assert any(o['id'] == order_id for o in request('/orders/my', token=customer['accessToken'])['data'])
    request(f'/orders/{order_id}', token=token, expected=404)  # Another account cannot read it.
    order = request(f'/admin/orders/{order_id}', token=token)['data']
    assert order['userId'] == customer['user']['id'] and order['status'] == 'Pending'
    assert order['allowedActions'] == ['Confirmed', 'Cancelled']
    assert request('/admin/orders', token=token)['data']['isDemo'] is False
    request(f'/admin/orders/{order_id}/state', 'PATCH', {'targetState': 'Unknown'}, token, 400)
    request(f'/admin/orders/{order_id}/state', 'PATCH', {'targetState': 'Confirmed'}, customer['accessToken'], 403)
    request(f'/admin/orders/{order_id}/state', 'PATCH', {'targetState': 'Confirmed', 'note': 'Smoke confirm'}, token)
    assert request(f'/admin/products/{product_id}', token=token)['data']['stockQuantity'] == 3
    assert request(f'/products/{product_id}')['data']['stockQuantity'] == 3
    request(f'/admin/orders/{order_id}/state', 'PATCH', {'targetState': 'Confirmed'}, token, 400)
    request(f'/orders/{order_id}/cancel', 'PATCH', token=customer['accessToken'])
    assert request(f'/admin/products/{product_id}', token=token)['data']['stockQuantity'] == 5
    detail = request(f'/orders/{order_id}', token=customer['accessToken'])['data']
    assert detail['status'] == 'Cancelled' and len(detail['histories']) == 3
    assert not detail['allowedActions']
    notifications = request('/orders/notifications', token=customer['accessToken'])['data']
    assert any(n['orderId'] == order_id and n['status'] == 'Cancelled' for n in notifications)
    request(f'/admin/products/{product_id}', 'DELETE', token=token)
    request(f'/products/{product_id}', expected=404)
    assert not any(p['id'] == product_id for p in request('/products')['data'])
    assert not validate([item])
finally:
    request(f'/admin/products/{product_id}', 'DELETE', token=token)

# Category CRUD and cycle/reference guards.
category = request('/admin/categories', 'POST', {'name': 'Test-' + uuid.uuid4().hex[:10], 'parentCategoryId': None}, token, 201)['data']['id']
child = request('/admin/categories', 'POST', {'name': 'Con', 'parentCategoryId': category}, token, 201)['data']['id']
request(f'/admin/categories/{category}', 'DELETE', token=token, expected=409)
request(f'/admin/categories/{category}', 'PUT', {'name': 'Vong lap', 'parentCategoryId': child}, token, 400)
request(f'/admin/categories/{child}', 'PUT', {'name': 'Da sua', 'parentCategoryId': None}, token)
request(f'/admin/categories/{child}', 'DELETE', token=token)
request(f'/admin/categories/{category}', 'DELETE', token=token)

# Account CRUD, immediate token revocation after locking, and self-lock protection.
account = {'fullName': 'Tai khoan test', 'email': 'account-' + uuid.uuid4().hex[:10] + '@example.test',
           'password': 'Account123!', 'role': 'Customer', 'isActive': True}
account_id = request('/admin/users', 'POST', account, token, 201)['data']['id']
account_token = request('/auth/login', 'POST', {'email': account['email'], 'password': account['password']})['data']['accessToken']
request('/auth/me', token=account_token)
request(f'/admin/users/{account_id}', 'DELETE', token=token)
request('/auth/me', token=account_token, expected=401)
request('/auth/login', 'POST', {'email': account['email'], 'password': account['password']}, expected=401)
request(f'/admin/users/{account_id}', 'PUT', {**account, 'password': None, 'fullName': 'Da sua'}, token)
request('/auth/login', 'POST', {'email': account['email'], 'password': account['password']})
request(f'/admin/users/{user_id}', 'DELETE', token=token, expected=400)
request('/admin/users', token=token)
request('/admin/categories/manage', token=token)

# Voucher CRUD, expiration/range checks and eligibility integration.
voucher = {'code': 'TEST-' + uuid.uuid4().hex[:10], 'discountType': 'Percent', 'value': 10,
           'minOrderValue': 0, 'expiryDate': '2099-01-01T00:00:00Z', 'usageLimit': 10, 'isActive': True}
voucher_id = request('/admin/vouchers', 'POST', voucher, token, 201)['data']['id']
request('/admin/vouchers', 'POST', voucher, token, 409)
request('/admin/vouchers', 'POST', {**voucher, 'value': 101}, token, 400)
request('/admin/vouchers', 'POST', {**voucher, 'expiryDate': '2020-01-01T00:00:00Z'}, token, 400)
request(f'/admin/vouchers/{voucher_id}', 'PUT', {**voucher, 'value': 15}, token)
request('/admin/vouchers', token=token)
request(f'/admin/vouchers/{voucher_id}', 'DELETE', token=token)

request('/admin/reports/export?format=csv', token=token, expected=400)
request('/admin/reports/export?format=pdf&from=2026-11-28&to=2026-01-01', token=token, expected=400)
xlsx = request('/admin/reports/export?format=excel', token=token)
with zipfile.ZipFile(io.BytesIO(xlsx)) as archive:
    assert 'xl/workbook.xml' in archive.namelist()
    assert order['orderCode'].encode() in archive.read('xl/sharedStrings.xml')
pdf = request('/admin/reports/export?format=pdf', token=token)
assert pdf.startswith(b'%PDF-'), 'Not a valid PDF header'
print(f'PASS: {checks} HTTP checks plus authorization, CRUD, cache invalidation, validation-chain, checkout, order lifecycle, stock and export assertions.')
