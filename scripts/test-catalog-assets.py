"""Check imported JSON/SQLite/local image serving and the admin multipart upload workflow.

Requires the development API running. Uses Pillow from requirements-crawl.txt.
Creates one product and archives it after checking image persistence.
"""
import io
import json
import sqlite3
import sys
import urllib.error
import urllib.request
import uuid
from pathlib import Path
from concurrent.futures import ThreadPoolExecutor
from PIL import Image

sys.stdout.reconfigure(encoding='utf-8')
ROOT = Path(__file__).resolve().parents[1]
BASE = 'http://localhost:5247'
checks = 0


def call(path, method='GET', body=None, token=None, expected=200, content_type='application/json'):
    global checks
    payload = json.dumps(body).encode() if isinstance(body, dict) else body
    headers = {'Content-Type': content_type}
    if token: headers['Authorization'] = 'Bearer ' + token
    req = urllib.request.Request(BASE + path, data=payload, method=method, headers=headers)
    try:
        with urllib.request.urlopen(req, timeout=60) as response:
            status, content, response_headers = response.status, response.read(), response.headers
    except urllib.error.HTTPError as error:
        status, content, response_headers = error.code, error.read(), error.headers
    assert status == expected, f'{method} {path}: {status}, expected {expected}; {content[:250]!r}'
    checks += 1
    if 'json' in response_headers.get('Content-Type', ''): return json.loads(content)
    return content


def upload(data, filename='test.png', token=None, expected=201):
    boundary = 'ElectroShop' + uuid.uuid4().hex
    body = (f'--{boundary}\r\nContent-Disposition: form-data; name="file"; filename="{filename}"\r\n'
            'Content-Type: image/png\r\n\r\n').encode() + data + f'\r\n--{boundary}--\r\n'.encode()
    return call('/api/admin/assets/products', 'POST', body, token, expected, 'multipart/form-data; boundary=' + boundary)


products = json.loads((ROOT / 'data/xuanvinh/products.json').read_text(encoding='utf-8'))
assert len(products) == 300 and len({tuple(p['categoryPath']) for p in products}) == 12
images = [i for p in products for i in p['images']]
assert len(images) == 624
connection = sqlite3.connect(ROOT / 'backend/ElectroShop.Api/App_Data/electroshop.db')
assert connection.execute('PRAGMA integrity_check').fetchone()[0] == 'ok'
rows = connection.execute("SELECT Id,Sku,ImageUrl,SpecsJson FROM Products WHERE Sku LIKE 'XV-%'").fetchall()
assert len(rows) == 300 and len({row[1] for row in rows}) == 300
assert all(row[2].startswith('/media/uploads/') and row[2].count('/') == 3 for row in rows)
assert not connection.execute('PRAGMA foreign_key_check').fetchall()

def check_image(item):
    req = urllib.request.Request(BASE + item['localUrl'])
    with urllib.request.urlopen(req, timeout=30) as response:
        assert response.status == 200 and response.headers.get('Content-Type', '').startswith('image/')
        assert response.headers.get('X-Content-Type-Options') == 'nosniff'
        content = response.read()
    with Image.open(io.BytesIO(content)) as image: image.verify()
    assert len(content) == item['bytes']

with ThreadPoolExecutor(max_workers=6) as executor:
    list(executor.map(check_image, images))
assets = json.loads((ROOT / 'data/xuanvinh/assets.json').read_text(encoding='utf8'))
with ThreadPoolExecutor(max_workers=3) as executor: list(executor.map(check_image, assets))
print(f'PASS: {len(rows)} SQLite products, {len(images)} product images and {len(assets)} site assets served locally.')

token = call('/api/auth/login', 'POST', {'email': 'admin@electroshop.local', 'password': 'Admin123!'})['data']['accessToken']
image_buffer = io.BytesIO(); Image.new('RGB', (2000, 1000), (255, 100, 30)).save(image_buffer, format='PNG')
image_bytes = image_buffer.getvalue()
upload(image_bytes, expected=401)
upload(b'<svg onload="alert(1)"></svg>', 'fake.png', token, 400)
upload(image_bytes, 'fake.svg', token, 400)
upload(b'', token=token, expected=400)
upload(b'x' * (6 * 1024 * 1024 + 1), token=token, expected=400)
tiny = io.BytesIO(); Image.new('RGB', (4, 4)).save(tiny, format='PNG')
upload(tiny.getvalue(), token=token, expected=400)
uploaded = upload(image_bytes, token=token)['data']
assert uploaded['width'] == 1600 and uploaded['height'] == 800 and uploaded['imageUrl'].endswith('.webp')
content = call(uploaded['imageUrl'])
with Image.open(io.BytesIO(content)) as image: assert image.format == 'WEBP' and image.size == (1600, 800)
categories = call('/api/admin/categories', token=token)['data']
product = {'name': 'Upload integration test', 'sku': 'UPLOAD-' + uuid.uuid4().hex[:10], 'productType': 'Component',
           'categoryId': categories[0]['id'], 'basePrice': 100000, 'stockQuantity': 0, 'isActive': True,
           'specsJson': '{}', 'imageUrl': uploaded['imageUrl']}
identifier = call('/api/admin/products', 'POST', product, token, 201)['data']['id']
try:
    assert call(f'/api/products/{identifier}')['data']['imageUrl'] == uploaded['imageUrl']
    call('/api/admin/products', 'POST', {**product, 'sku': 'MISSING-IMAGE', 'imageUrl': '/media/uploads/missing.webp'}, token, 400)
    call('/api/admin/products', 'POST', {**product, 'sku': 'INVALID-PRICE', 'basePrice': 1.123}, token, 400)
    call('/api/admin/products', 'POST', {**product, 'sku': 'INVALID-JSON', 'specsJson': '[]'}, token, 400)
    call('/api/admin/products', 'POST', {**product, 'sku': 'INVALID SKU'}, token, 400)
finally: call(f'/api/admin/products/{identifier}', 'DELETE', token=token)
sample_id = rows[0][0]
detail = call(f'/api/products/{sample_id}')['data']
spec = json.loads(detail['specsJson'])
assert spec['images'] and spec['source']['sourceUrl'].startswith('https://xuanvinh.vn/products/')
filtered = call('/api/admin/products?categoryId=' + str(detail['categoryId']) + '&pageSize=100', token=token)['data']
assert filtered['items'] and all(p['categoryId'] == detail['categoryId'] for p in filtered['items'])
call('/swagger/v1/swagger.json')
connection.close()
print(f'PASS: {checks} HTTP upload/product/validation checks, image resize/WebP conversion, product gallery metadata and category filter.')
