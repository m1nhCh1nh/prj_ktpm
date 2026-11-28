"""Public catalog -> validated local images + JSON -> idempotent SQLite import.

python scripts/crawl-xuanvinh.py --limit 300
python scripts/crawl-xuanvinh.py --import-only --archive-demo
No accounts, checkout, search, or private endpoints are requested.
"""
from __future__ import annotations
import argparse
from concurrent.futures import ThreadPoolExecutor, as_completed
from datetime import datetime, timezone
from decimal import Decimal, InvalidOperation
import hashlib
import io
import json
from pathlib import Path
import re
import sqlite3
import sys
import threading
import time
import urllib.error
import urllib.parse
import urllib.request
import urllib.robotparser
from collections import Counter
from bs4 import BeautifulSoup
from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
API = ROOT / 'backend/ElectroShop.Api'
DATA = ROOT / 'data/xuanvinh'
MEDIA = API / 'wwwroot/media/uploads'
AGENT = 'ElectroShopCatalogImporter/1.0 (local educational catalog)'
BASE = 'https://xuanvinh.vn'
COLLECTIONS = [
    ('laptop', ['Laptop'], 'Laptop'),
    ('bo-vi-xu-ly', ['Linh kiện PC', 'Bộ vi xử lý'], 'Component'),
    ('bo-mach-chu', ['Linh kiện PC', 'Bo mạch chủ'], 'Component'),
    ('card-do-hoa', ['Linh kiện PC', 'Card đồ họa'], 'Component'),
    ('bo-nho-trong', ['Linh kiện PC', 'Bộ nhớ RAM'], 'Component'),
    ('o-cung-the-ran', ['Linh kiện PC', 'Ổ cứng SSD'], 'Component'),
    ('man-hinh', ['Màn hình'], 'Component'),
    ('vo-may', ['Linh kiện PC', 'Vỏ máy'], 'Component'),
    ('bo-nguon', ['Linh kiện PC', 'Bộ nguồn'], 'Component'),
    ('tan-nhiet', ['Linh kiện PC', 'Tản nhiệt'], 'Component'),
    ('ban-phim-gaming-1', ['Gaming Gear', 'Bàn phím'], 'Component'),
    ('chuot-gaming-1', ['Gaming Gear', 'Chuột'], 'Component'),
]
_request_lock = threading.Lock()
_last_request = 0.0


def log(message): print(message, flush=True)


def atomic_json(path, value):
    path.parent.mkdir(parents=True, exist_ok=True)
    temporary = path.with_suffix(path.suffix + '.tmp')
    temporary.write_text(json.dumps(value, ensure_ascii=False, indent=2), encoding='utf-8')
    temporary.replace(path)


def allowed_host(url):
    host = urllib.parse.urlparse(url).hostname or ''
    return host in ('xuanvinh.vn', 'www.xuanvinh.vn', 'hstatic.net') or host.endswith('.hstatic.net')


def fetch(url, max_bytes=20_000_000):
    global _last_request
    if not allowed_host(url): raise ValueError('Unexpected source host: ' + url)
    for attempt in range(3):
        with _request_lock:
            delay = .20 - (time.monotonic() - _last_request)
            if delay > 0: time.sleep(delay)
            _last_request = time.monotonic()
        try:
            request = urllib.request.Request(url, headers={'User-Agent': AGENT, 'Accept': '*/*'})
            with urllib.request.urlopen(request, timeout=40) as response:
                if not allowed_host(response.url): raise ValueError('Unexpected redirect host')
                content = response.read(max_bytes + 1)
                if len(content) > max_bytes: raise ValueError('Source file exceeds size limit')
                return content
        except urllib.error.HTTPError as error:
            if error.code not in (429, 500, 502, 503, 504) or attempt == 2: raise
            time.sleep(min(30, int(error.headers.get('Retry-After', 2 ** (attempt + 1)))))
        except (urllib.error.URLError, TimeoutError):
            if attempt == 2: raise
            time.sleep(2 ** (attempt + 1))


def image_info(content):
    with Image.open(io.BytesIO(content)) as image:
        width, height, format_name = image.width, image.height, image.format
        image.verify()
    extensions = {'JPEG': '.jpg', 'PNG': '.png', 'WEBP': '.webp', 'GIF': '.gif'}
    if format_name not in extensions or min(width, height) < 50 or width * height > 50_000_000:
        raise ValueError('Unsupported image format/dimensions')
    return width, height, extensions[format_name]


def download_image(url, folder):
    url = urllib.parse.urljoin(BASE, url)
    digest = hashlib.sha256(url.encode()).hexdigest()[:20]
    folder.mkdir(parents=True, exist_ok=True)
    existing = next((p for p in folder.glob(digest + '.*') if p.suffix in ('.jpg', '.png', '.webp', '.gif')), None)
    content = existing.read_bytes() if existing else fetch(url, 15_000_000)
    width, height, extension = image_info(content)
    path = folder / (digest + extension)
    if not existing:
        temp = folder / (digest + '.tmp')
        temp.write_bytes(content); temp.replace(path)
    return {'sourceUrl': url, 'localUrl': '/media/uploads/' + path.name,
            'bytes': len(content), 'sha256': hashlib.sha256(content).hexdigest(), 'width': width, 'height': height}


def parse_specifications(body):
    soup = BeautifulSoup(body or '', 'html.parser')
    result = {}
    for row in soup.select('tr'):
        cells = row.find_all(['th', 'td'], recursive=False)
        if len(cells) >= 2:
            key = ' '.join(cells[0].get_text(' ', strip=True).split())[:120]
            value = ' '.join(cells[1].get_text(' ', strip=True).split())[:700]
            if key and value: result[key] = value
        if len(result) >= 40: break
    return result


def normalize(source, collection, image_limit):
    slug, category, product_type = collection
    variants = source.get('variants') or []
    priced = []
    for variant in variants:
        try: price = Decimal(str(variant.get('price') or 0))
        except InvalidOperation: continue
        if price.is_finite() and 0 < price <= Decimal('999999999999.99'): priced.append((variant, price))
    if not priced: raise ValueError('No public positive price')
    variant, price = next(((v, p) for v, p in priced if v.get('available')), priced[0])
    source_id = int(source['id'])
    urls = [item.get('src') for item in ([source.get('image') or {}] + (source.get('images') or [])) if item.get('src')]
    urls = list(dict.fromkeys(urls))[:image_limit]
    if not urls: raise ValueError('No source product image')
    return {'sourceId': source_id, 'sourceUrl': BASE + '/products/' + source['handle'],
        'name': source['title'].strip()[:200], 'sourceName': source['title'].strip(), 'sku': f'XV-{source_id}',
        'productType': product_type, 'categoryPath': category, 'collection': slug,
        'basePrice': float(price), 'stockQuantity': max(0, int(variant.get('inventory_quantity') or 0)),
        'stockSource': 'public variant inventory_quantity; not inferred from availability',
        'isActive': bool(source.get('available', False)),
        'imageSources': urls, 'imageUrl': None, 'images': [],
        'specifications': parse_specifications(source.get('body_html')),
        'vendor': source.get('vendor'), 'sourceProductType': source.get('product_type'),
        'sourceSku': variant.get('sku'), 'sourceVariantId': variant.get('id'),
        'sourceInventoryPolicy': variant.get('inventory_policy'), 'sourceAvailable': source.get('available'),
        'compareAtPrice': str(variant.get('compare_at_price') or ''), 'sourceUpdatedAt': source.get('updated_at')}


def select_products(limit, image_limit):
    pools = []
    errors = []
    for collection in COLLECTIONS:
        slug = collection[0]
        path = DATA / 'raw' / (slug + '.json')
        # A larger candidate pool allows image/price failures without reducing the final limit.
        raw = json.loads(fetch(f'{BASE}/collections/{slug}/products.json?limit=60&page=1'))
        atomic_json(path, raw)
        pool = []
        for product in raw.get('products', []):
            try: pool.append(normalize(product, collection, image_limit))
            except (ValueError, KeyError, TypeError) as error:
                errors.append({'sourceId': product.get('id'), 'stage': 'normalize', 'error': str(error)})
        log(f'Candidates {slug}: {len(pool)}')
        pools.append(pool)
    selected, seen = [], set()
    # Round-robin balances categories and removes cross-listed duplicates.
    while any(pools):
        for pool in pools:
            while pool and pool[0]['sourceId'] in seen: pool.pop(0)
            if pool:
                product = pool.pop(0); selected.append(product); seen.add(product['sourceId'])
    return selected, errors


def download_product(product):
    failures = []
    for url in product.pop('imageSources'):
        try: product['images'].append(download_image(url, MEDIA))
        except Exception as error: failures.append({'sourceId': product['sourceId'], 'url': url, 'stage': 'image', 'error': str(error)})
    if product['images']: product['imageUrl'] = product['images'][0]['localUrl']
    return product, failures


def crawl(args):
    robots = fetch(BASE + '/robots.txt').decode('utf-8')
    rules = urllib.robotparser.RobotFileParser(); rules.parse(robots.splitlines())
    for slug, _, _ in COLLECTIONS:
        if not rules.can_fetch(AGENT, f'{BASE}/collections/{slug}/products.json'):
            raise RuntimeError('robots.txt disallows catalog endpoint: ' + slug)
    DATA.mkdir(parents=True, exist_ok=True); (DATA / 'robots.txt').write_text(robots, encoding='utf-8')
    candidates, errors = select_products(args.limit, args.images_per_product)
    products = []
    for start in range(0, len(candidates), 24):
        batch = candidates[start:start + min(24, args.limit - len(products))]
        if not batch: break
        with ThreadPoolExecutor(max_workers=args.workers) as executor:
            futures = {executor.submit(download_product, p): i for i, p in enumerate(batch)}
            completed = []
            for future in as_completed(futures):
                product, failures = future.result(); errors.extend(failures)
                if product['imageUrl']: completed.append((futures[future], product))
            products.extend(p for _, p in sorted(completed))
        atomic_json(DATA / 'products.partial.json', products)
        log(f'Downloaded products: {len(products)}/{args.limit}; images: {sum(len(p["images"]) for p in products)}')
        if len(products) >= args.limit: break
    if len(products) < args.limit: raise RuntimeError(f'Only {len(products)} valid products; inspect products.partial.json')
    assets = []
    home = BeautifulSoup(fetch(BASE + '/').decode('utf-8'), 'html.parser')
    for img in home.select('img'):
        alt = img.get('alt', '')
        if not re.search(r'slider|banner|logo', alt, re.I): continue
        url = img.get('data-src') or img.get('src')
        if not url or url.startswith('data:'): continue
        try:
            asset = download_image(url, MEDIA); asset['alt'] = alt; assets.append(asset)
        except Exception as error: errors.append({'url': url, 'stage': 'site-asset', 'error': str(error)})
        if len(assets) >= 6: break
    atomic_json(DATA / 'products.json', products)
    atomic_json(DATA / 'assets.json', assets)
    atomic_json(DATA / 'crawl-report.json', {'source': BASE, 'crawledAtUtc': datetime.now(timezone.utc).isoformat(),
        'productCount': len(products), 'imageCount': sum(len(p['images']) for p in products),
        'siteAssetCount': len(assets), 'categoryCounts': dict(Counter(' / '.join(p['categoryPath']) for p in products)),
        'errors': errors, 'imagesPerProduct': args.images_per_product,
        'inventoryNote': 'Public inventory values are retained; availability does not imply a positive quantity.'})
    log('Crawl complete: ' + str(DATA / 'products.json'))


def specs_json(product):
    data = {'vendor': product['vendor'], 'specifications': dict(product['specifications']),
        'images': [i['localUrl'] for i in product['images']],
        'source': {k: product.get(k) for k in ['sourceId','sourceUrl','sourceName','sourceProductType','sourceSku',
            'sourceVariantId','sourceInventoryPolicy','sourceAvailable','stockSource','sourceUpdatedAt']}}
    result = json.dumps(data, ensure_ascii=False)
    while len(result) > 19000 and data['specifications']:
        data['specifications'].pop(next(reversed(data['specifications'])))
        result = json.dumps(data, ensure_ascii=False)
    return result


def validate(products):
    if not products: raise ValueError('Product data is empty')
    skus, sources = set(), set()
    count = 0
    for product in products:
        if product['sku'] in skus or product['sourceId'] in sources: raise ValueError('Duplicate product identity')
        skus.add(product['sku']); sources.add(product['sourceId'])
        if not product['name'].strip() or len(product['name']) > 200 or len(product['sku']) > 64: raise ValueError('Invalid product name/SKU')
        if not 0 < Decimal(str(product['basePrice'])) <= Decimal('999999999999.99'): raise ValueError('Invalid price')
        if product['stockQuantity'] < 0 or not product['categoryPath'] or not product['images']: raise ValueError('Invalid stock/category/images')
        if product['productType'] not in ('Laptop','Phone','Component'): raise ValueError('Invalid product type')
        for item in product['images']:
            path = (API / 'wwwroot' / item['localUrl'].lstrip('/')).resolve()
            if not path.is_relative_to(MEDIA.resolve()): raise ValueError('Unsafe media path')
            raw = path.read_bytes(); image_info(raw)
            if hashlib.sha256(raw).hexdigest() != item['sha256']: raise ValueError('Image hash mismatch')
            count += 1
        json.loads(specs_json(product))
    return {'validProducts': len(products), 'validProductImages': count, 'categories': len({tuple(p['categoryPath']) for p in products})}


def import_sqlite(args):
    products = json.loads((DATA / 'products.json').read_text(encoding='utf-8'))
    validation = validate(products)
    database = args.database.resolve()
    if not database.exists(): raise RuntimeError('Start the API once to create/migrate SQLite before importing.')
    backup_path = database.parent / 'backups' / ('before-xuanvinh-' + datetime.now().strftime('%Y%m%d-%H%M%S-%f') + '.db')
    backup_path.parent.mkdir(parents=True, exist_ok=True)
    connection = sqlite3.connect(database, timeout=30)
    connection.execute('PRAGMA foreign_keys=ON')
    with sqlite3.connect(backup_path) as backup: connection.backup(backup)
    counters = {'inserted': 0, 'updated': 0, 'unchanged': 0, 'archivedDemo': 0}
    try:
        connection.execute('BEGIN IMMEDIATE')
        for product in products:
            parent = None
            for name in product['categoryPath']:
                found = connection.execute('SELECT Id FROM Categories WHERE Name=? AND ParentCategoryId IS ?', (name, parent)).fetchone()
                parent = found[0] if found else connection.execute('INSERT INTO Categories(Name,ParentCategoryId) VALUES (?,?)', (name, parent)).lastrowid
            fields = (product['name'], product['productType'], str(Decimal(str(product['basePrice']))), parent,
                      specs_json(product), product['imageUrl'], int(product['isActive']))
            existing = connection.execute('SELECT Id,Name,ProductType,BasePrice,CategoryId,SpecsJson,ImageUrl,IsActive FROM Products WHERE Sku=?', (product['sku'],)).fetchone()
            if existing:
                if tuple(existing[1:]) == fields: counters['unchanged'] += 1; continue
                # Reimports preserve locally managed stock rather than overwriting it with a scrape.
                connection.execute('UPDATE Products SET Name=?,ProductType=?,BasePrice=?,CategoryId=?,SpecsJson=?,ImageUrl=?,IsActive=? WHERE Id=?', fields + (existing[0],))
                counters['updated'] += 1
            else:
                connection.execute('INSERT INTO Products(Name,ProductType,BasePrice,CategoryId,SpecsJson,ImageUrl,IsActive,Sku,StockQuantity) VALUES (?,?,?,?,?,?,?,?,?)', fields + (product['sku'], product['stockQuantity']))
                counters['inserted'] += 1
        if args.archive_demo:
            counters['archivedDemo'] = connection.execute("UPDATE Products SET IsActive=0 WHERE Sku IN ('DEMO-LAPTOP-001','DEMO-PHONE-001','DEMO-COMPONENT-001') AND IsActive=1").rowcount
        if connection.execute('PRAGMA foreign_key_check').fetchall(): raise RuntimeError('Foreign key validation failed')
        connection.commit()
    except Exception:
        connection.rollback(); raise
    finally: connection.close()
    report = {**validation, **counters, 'database': str(database), 'backup': str(backup_path), 'importedAtUtc': datetime.now(timezone.utc).isoformat()}
    atomic_json(DATA / 'import-report.json', report); log(json.dumps(report, ensure_ascii=False))


def main():
    sys.stdout.reconfigure(encoding='utf-8')
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--limit', type=int, default=300)
    parser.add_argument('--images-per-product', type=int, default=3)
    parser.add_argument('--workers', type=int, default=4)
    parser.add_argument('--import-only', action='store_true')
    parser.add_argument('--archive-demo', action='store_true')
    parser.add_argument('--validate-only', action='store_true')
    parser.add_argument('--database', type=Path, default=API / 'App_Data/electroshop.db')
    args = parser.parse_args()
    if not 1 <= args.limit <= 600 or not 1 <= args.workers <= 6 or not 1 <= args.images_per_product <= 10: parser.error('Invalid crawl limits')
    if args.validate_only: log(json.dumps(validate(json.loads((DATA / 'products.json').read_text(encoding='utf-8'))))); return
    if args.import_only: import_sqlite(args)
    else: crawl(args)


if __name__ == '__main__': main()
