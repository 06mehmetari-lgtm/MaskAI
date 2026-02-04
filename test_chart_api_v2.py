import urllib.request
import json
import ssl

ctx = ssl.create_default_context()
ctx.check_hostname = False
ctx.verify_mode = ssl.CERT_NONE

url = 'https://bigpara.hurriyet.com.tr/api/v1/chart/tradingviewlight/history?symbol=THYAO&resolution=D&from=1672531200&to=1704067200' 

headers = {
    'User-Agent': 'Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/91.0.4472.124 Safari/537.36',
    'Referer': 'http://bigpara.hurriyet.com.tr/'
}

try:
    req = urllib.request.Request(url, headers=headers)
    with urllib.request.urlopen(req, context=ctx) as response:
        data = json.loads(response.read().decode('utf-8'))
        print(f"Data type: {type(data)}")
        if isinstance(data, list):
            print(f"Count: {len(data)}")
            if len(data) > 0:
                print(f"First item: {data[0]}")
            print(json.dumps(data[:5], indent=2))
        else:
            print(json.dumps(data, indent=2))
except Exception as e:
    print(f"Error: {e}")
