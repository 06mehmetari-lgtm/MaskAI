import urllib.request
import json
import ssl

try:
    ctx = ssl.create_default_context()
    ctx.check_hostname = False
    ctx.verify_mode = ssl.CERT_NONE

    url = 'http://bigpara.hurriyet.com.tr/api/v1/hisse/list'
    headers = {
        'User-Agent': 'Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/91.0.4472.124 Safari/537.36',
        'Referer': 'http://bigpara.hurriyet.com.tr/'
    }
    
    req = urllib.request.Request(url, headers=headers)
    with urllib.request.urlopen(req, context=ctx) as response:
        data_str = response.read().decode('utf-8')
        data = json.loads(data_str)
        
        # Print the type of data
        print(f"Data type: {type(data)}")
        
        if isinstance(data, dict):
            print("Keys:", data.keys())
            if 'data' in data:
                 print("First data item:", json.dumps(data['data'][0], indent=2))
            else:
                 first_key = next(iter(data))
                 print(f"First item under key '{first_key}':", json.dumps(data[first_key], indent=2))
        elif isinstance(data, list):
            if len(data) > 0:
                print("First item:", json.dumps(data[0], indent=2))
            else:
                print("Empty list")
        else:
            print("Unknown structure")

except Exception as e:
    print(f"Error: {e}")
