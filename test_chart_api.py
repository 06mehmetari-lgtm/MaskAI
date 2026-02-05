import urllib.request
import json
import ssl
import time

ctx = ssl.create_default_context()
ctx.check_hostname = False
ctx.verify_mode = ssl.CERT_NONE

# Calculate timestamps for "from" and "to" (last 1 year)
# But let's try without params first or guess them
url = 'https://bigpara.hurriyet.com.tr/api/v1/chart/tradingviewlight/history?symbol=THYAO&resolution=D&from=1672531200&to=1704067200' 
# url = 'https://bigpara.hurriyet.com.tr/api/v1/chart/tradingviewlight/history?symbol=THYAO'

headers = {
    'User-Agent': 'Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/91.0.4472.124 Safari/537.36',
    'Referer': 'http://bigpara.hurriyet.com.tr/'
}

try:
    req = urllib.request.Request(url, headers=headers)
    with urllib.request.urlopen(req, context=ctx) as response:
        data = json.loads(response.read().decode('utf-8'))
        print("Success!")
        print(f"Keys: {data.keys()}")
        if 't' in data:
            print(f"Data points: {len(data['t'])}")
        print(json.dumps(data, indent=2)[:500]) # First 500 chars
except Exception as e:
    print(f"Error: {e}")
