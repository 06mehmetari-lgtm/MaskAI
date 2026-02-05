import urllib.request
import json
import ssl

try:
    ctx = ssl.create_default_context()
    ctx.check_hostname = False
    ctx.verify_mode = ssl.CERT_NONE

    # url = 'http://bigpara.hurriyet.com.tr/api/v1/hisse/list'
    url = 'https://bigpara.hurriyet.com.tr/api/v1/borsa/hisseyuzeysel/THYAO'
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
            # Print first level keys and values
            # print(json.dumps(data, indent=2))
            
            # Print specific interesting fields if they exist
            print("Response:", json.dumps(data, indent=2))
        else:
            print("Unknown structure:", data)

except Exception as e:
    print(f"Error: {e}")
