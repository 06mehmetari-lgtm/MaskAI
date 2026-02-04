import urllib.request
import json
import ssl

ctx = ssl.create_default_context()
ctx.check_hostname = False
ctx.verify_mode = ssl.CERT_NONE

headers = {
    'User-Agent': 'Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/91.0.4472.124 Safari/537.36',
    'Referer': 'http://bigpara.hurriyet.com.tr/'
}

endpoints = [
    'https://bigpara.hurriyet.com.tr/api/v1/hisse/yukselenler',
    'https://bigpara.hurriyet.com.tr/api/v1/hisse/dusenler',
    'https://bigpara.hurriyet.com.tr/api/v1/hisse/hacimliler',
    'https://bigpara.hurriyet.com.tr/api/v1/borsa/canli-borsa',
    'https://bigpara.hurriyet.com.tr/api/v1/borsa/tum-hisseler',
    'https://bigpara.hurriyet.com.tr/api/v1/market/all-stocks-list-screen' # Guess
]

for url in endpoints:
    try:
        req = urllib.request.Request(url, headers=headers)
        with urllib.request.urlopen(req, context=ctx) as response:
            data = json.loads(response.read().decode('utf-8'))
            print(f"SUCCESS: {url}")
            if isinstance(data, list):
                print(f"  Count: {len(data)}")
                if len(data) > 0:
                   print(f"  Sample: {data[0]}")
            elif isinstance(data, dict):
                 print(f"  Keys: {data.keys()}")
                 if 'data' in data:
                     print(f"  Data Count: {len(data['data'])}")
                     if len(data['data']) > 0:
                         print( f"  Sample: {data['data'][0]}")
    except Exception as e:
        print(f"FAILED: {url} - {e}")
