# CSRF & Cookie Demo Server

## Overview 📖 
This project started with a simple idea:  
- Build a minimal **server from scratch** on .NET 9.0.  
- Create **two clients**:
  - **Legit frontend**: a dedicated client with some interactive state.  
  - **Malicious site**: simulates an attacker trying to exploit cookies.

The goal was to **see CSRF in action** and understand how cookies, headers, and tokens work at the wire level.

---

## Motivation 🎯 
While experimenting, using reflection I was able to see the properties and fields of the request object which
### encouraged me to go on a little tangent.

## Request Headers Returned by HTTPListnerContext using reflection

FYI: This field produced an exception and hence decided to skip it since no Certificate was provided by the request.
Exception: Skipped Field -> ClientCertificateError

---------------------------
Request Headers
---------------------------
AcceptTypes =
UserLanguages =
Cookies = System.Net.CookieCollection
ContentEncoding = System.Text.UTF8Encoding+UTF8EncodingSealed
ContentType = application/json
IsLocal = True
IsWebSocketRequest = False
KeepAlive = True
QueryString = System.Collections.Specialized.NameValueCollection
RawUrl = /
UserAgent =
UserHostAddress = 127.0.0.1:8080
UserHostName = localhost:8080
UrlReferrer =
Url = http://localhost:8080/
ProtocolVersion = 1.1
Exception: Skipped Field -> ClientCertificateError
ContentLength64 = 23
HasEntityBody = True
Headers = Host: localhost:8080
Content-type: application/json
Content-Length: 23


HttpMethod = POST
InputStream = System.Net.HttpRequestStream
IsAuthenticated = False
IsSecureConnection = False
LocalEndPoint = 127.0.0.1:8080
RemoteEndPoint = 127.0.0.1:58018
RequestTraceIdentifier = a81b3bab-3d11-4717-a435-c6c80c270e23
ServiceName =
TransportContext = System.Net.HttpListenerRequest+Context

---------------------------
 END OF REQUEST


# And I discovered:

## Content-Length and Body Mismatch
- Sending oversized payloads (`Content-Length` much larger than actual body) (Basically lying and telling the server that there is actually more bytes than to be sent of the body than there actually is) caused **trailing zeros** and delays.  
  -  POST / HTTP/1.1
     Host: localhost:8080
     Content-type: application/json
     **Content-Length: 40**, notice I said "40", but if you count the actual number of characters below there actually "23".
    
     **{"name":"John Stewart"}**
  - Output -> Raw bytes:
              123 34 110 97 109 101 34 58 34 74 111 104 110 32 83 116 101 119 97 114 116 34 125 10 10 0 0 0 0 0 0 0 0 0 0 0 0 0 0 0 (notice the trailing zeros)
  - This is more than a quirk — it’s a potential **resource exhaustion attack**, whereby according to my research, certain servers, if not handled, could hang indefinitely just waiting for the rest of the byte to be send. Therefore blocking any other incoming requests OR an individual could specify a very larger Content-Length and the server would have to fill in those trailing zeros (which could be millions!).
  -  **Content-Length: 2000000 (!)**
  - According to my research, production servers defend against this with **timeouts** and **request size limits**.

I tested this out by generating a million (~1MB) bytes for the body, and took about ~10secs for the server to process this single request, and the reality check of how import system scalability is for applications with hundreds of thousands to millions of users....

# Try this out yourself 
Run the backend server (or any server that doesn't enforce **request size limits** or **timeouts**) and see how long it takes to process that request.

```bash
## 🧪 Testing Commands

### 1. Generate a million characters

# Linux/macOS (head + tr)
head -c 1000000 < /dev/zero | tr '\0' 'A' > payload.txt

# Cross‑platform Unix (dd)
dd if=/dev/zero bs=1 count=1000000 | tr '\0' 'B' > payload.txt

# Python (works everywhere)
python3 -c "print('X' * 1000000)" > payload.txt

# Windows PowerShell
'Y' * 1000000 | Out-File -Encoding ASCII payload.txt


### 2. Send request with oversized Content-Length

# Raw HTTP request (conceptual)
POST /upload HTTP/1.1
Host: localhost:5000
Content-Type: text/plain
Content-Length: 2000000

<1 million characters here>

# Using curl (legit request)
curl -X POST http://localhost:5000/upload \
     -H "Content-Type: text/plain" \
     --data-binary @payload.txt

# Using curl (oversized Content-Length)
curl -X POST http://localhost:5000/upload \
     -H "Content-Type: text/plain" \
     -H "Content-Length: 2000000" \
     --data-binary @payload.txt


### 3. Netcat / Alternatives

# Linux/macOS (netcat)
nc localhost 5000 <<EOF
POST /upload HTTP/1.1
Host: localhost:5000
Content-Type: text/plain
Content-Length: 2000000

$(cat payload.txt)
EOF

# Windows (Ncat from Nmap)
ncat.exe localhost 5000 < payload.txt

# Telnet (less reliable)
telnet localhost 5000
# (then paste raw HTTP request)

# Socat (Linux/macOS)
socat - TCP:localhost:5000 < payload.txt
```

# Cookies and CSRF tokens 🍪
A shiny coin and a tasty cookie side by side.

I initially encountered this in django **{% CSRF_token %}**

- Cookies aren’t magic — browsers store them with domain/path rules and send them automatically in the `Cookie` header.
- CSRF protection comes from **tokens**, not cookies.  
  - Frameworks like Django inject `{% csrf_token %}` into forms.  
  - It’s literally a hidden input carrying a secret value that attackers can’t guess.

---

## 🛡️ What I Learned
- How browsers store cookies and attach them to requests.
- Why CSRF attacks work when cookies are automatic.
- How CSRF tokens stop forged requests.
- Why system design matters: scaling, limits, and resilience.

---

## ⚙️ Project Structure
- **Server**: custom backend handling requests, cookies, and CSRF validation.
- **Frontend Client** (/Client/LegitClient.html): HTML + JS app that interacts with the server, including state and CSRF token handling.
- **Malicious Client**(/Client/MaliciousClient.html): simulates a hostile site trying to exploit cookies without a valid CSRF token.

---

## 💡 Key Takeaway
Building from scratch revealed that **web security isn’t magic** — it’s careful design.  
- Cookies identify *who* you are.  
- CSRF tokens prove *where* the request came from.  
- Limits and timeouts protect against resource exhaustion.  

System design isn’t optional. It’s survival.

# BTW be sure to toggle this to switch CSRF validation on or off and be sure to modify the host ports in the html files

```csharp
		bool ValidateCSRF = true; // toggle this to check for CSRF or ignore it.
```

```html
fetch("http://localhost:8080/transfer".... (in LegitClient.html)

<form
    id="attackForm"
    method="POST"
    action="http://localhost:8080/transfer"
> .... (in MaliciousClient.html)
```
```html
<form id="attackForm" method="POST" action="http://localhost:8080/transfer"
> .... (in MaliciousClient.html)
```
