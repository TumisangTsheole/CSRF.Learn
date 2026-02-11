# CSRF & Cookie Demo Server

## Overview 📖

This project started with a simple idea:

- Build a minimal **server from scratch** on .NET 9.0
- Create **two clients**:
  - **Legit frontend**: a dedicated client with interactive state
  - **Malicious site**: simulates an attacker trying to exploit cookies

The goal was to **see CSRF in action** and understand how cookies, headers, and tokens work at the wire level.

---

## Motivation 🎯

While experimenting with reflection to inspect the properties and fields of the request object, I discovered some interesting behavior that encouraged me to explore further.

### Request Headers Returned by HTTPListenerContext

Using reflection, I was able to examine the complete request structure:

```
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
```

**Note:** The `ClientCertificateError` field was skipped as it threw an exception (no certificate was provided by the request).

---

## Critical Discovery: Content-Length Mismatch Attack 🚨

### The Issue

Sending oversized payloads where `Content-Length` is much larger than the actual body causes **trailing zeros** and delays.

**Example Request:**
```http
POST / HTTP/1.1
Host: localhost:8080
Content-Type: application/json
Content-Length: 40

{"name":"John Stewart"}
```

Notice: `Content-Length` claims **40 bytes**, but the actual body is only **23 characters**.

**Server Output:**
```
Raw bytes: 123 34 110 97 109 101 34 58 34 74 111 104 110 32 83 116 101 119 97 114 116 34 125 10 10 0 0 0 0 0 0 0 0 0 0 0 0 0 0 0
```

Notice the trailing zeros padding to meet the declared content length.

### The Attack Vector

This is more than a quirk — it's a potential **resource exhaustion attack**:

- Certain servers, if not properly configured, could hang indefinitely waiting for the remaining bytes
- This blocks incoming requests and consumes server resources
- An attacker could specify a massive `Content-Length` (e.g., `Content-Length: 2000000`)
- The server would allocate memory and wait, potentially filling it with millions of trailing zeros

**Real-World Impact:**

I tested this by generating ~1MB of payload data. The server took approximately **10 seconds** to process a single request. This demonstrates the critical importance of system scalability for applications serving hundreds of thousands to millions of users.

**Defense Mechanisms:**

Production servers defend against this attack with:
- **Timeouts**: Kill connections that don't send data within expected timeframes
- **Request size limits**: Reject requests exceeding maximum allowed size
- **Connection pooling**: Prevent a single request from monopolizing resources

---

## Try It Yourself 🧪

Run the backend server (or any server without proper **request size limits** or **timeouts**) to see how long it takes to process oversized requests.

### 1. Generate Test Payload

**Linux/macOS (head + tr):**
```bash
head -c 1000000 < /dev/zero | tr '\0' 'A' > payload.txt
```

**Cross-platform Unix (dd):**
```bash
dd if=/dev/zero bs=1 count=1000000 | tr '\0' 'B' > payload.txt
```

**Python (works everywhere):**
```bash
python3 -c "print('X' * 1000000)" > payload.txt
```

**Windows PowerShell:**
```powershell
'Y' * 1000000 | Out-File -Encoding ASCII payload.txt
```

### 2. Send Request with Oversized Content-Length

**Using curl (legitimate request):**
```bash
curl -X POST http://localhost:5000/upload \
     -H "Content-Type: text/plain" \
     --data-binary @payload.txt
```

**Using curl (oversized Content-Length):**
```bash
curl -X POST http://localhost:5000/upload \
     -H "Content-Type: text/plain" \
     -H "Content-Length: 2000000" \
     --data-binary @payload.txt
```

### 3. Alternative Testing Methods

**Linux/macOS (netcat):**
```bash
nc localhost 5000 <<EOF
POST /upload HTTP/1.1
Host: localhost:5000
Content-Type: text/plain
Content-Length: 2000000

$(cat payload.txt)
EOF
```

**Windows (Ncat from Nmap):**
```cmd
ncat.exe localhost 5000 < payload.txt
```

**Socat (Linux/macOS):**
```bash
socat - TCP:localhost:5000 < payload.txt
```

---

## Cookies and CSRF Tokens 🍪

### The Basics

I initially encountered CSRF protection in Django with `{% csrf_token %}`.

**Key Insights:**

- **Cookies aren't magic** — browsers store them with domain/path rules and automatically send them in the `Cookie` header
- **CSRF protection comes from tokens, not cookies**
- Frameworks like Django inject `{% csrf_token %}` into forms as a hidden input carrying a secret value that attackers can't guess
- The token proves the request originated from your legitimate application, not a malicious third-party site

### How It Works

1. **Cookies identify WHO you are** (session/authentication)
2. **CSRF tokens prove WHERE the request came from** (origin validation)
3. Attackers can trigger your browser to send cookies, but they can't read or forge the CSRF token

---

## What I Learned 🛡️

- How browsers store cookies and attach them to requests automatically
- Why CSRF attacks work when cookies are sent automatically to any matching domain
- How CSRF tokens stop forged requests by requiring a secret value
- Why system design matters: scaling, limits, and resilience aren't optional features
- The importance of request validation and resource protection in production systems

---

## Project Structure ⚙️

```
.
├── Server/                  # Custom .NET backend
│   └── Program.cs          # Request handling, cookies, CSRF validation
├── Client/
│   ├── LegitClient.html    # HTML + JS app with CSRF token handling
│   └── MaliciousClient.html # Simulates hostile site exploiting cookies
└── README.md
```

### Components

- **Server**: Custom backend handling requests, cookies, and CSRF validation
- **Frontend Client** (`/Client/LegitClient.html`): HTML + JS app that interacts with the server, including state and CSRF token handling
- **Malicious Client** (`/Client/MaliciousClient.html`): Simulates a hostile site trying to exploit cookies without a valid CSRF token

---

## Configuration 🔧

### Toggle CSRF Validation

In the server code:

```csharp
bool ValidateCSRF = true; // Toggle to enable/disable CSRF validation
```

### Update Host Ports

Make sure the ports match across all files:

**In `LegitClient.html`:**
```javascript
fetch("http://localhost:8080/transfer", {
    // ... request configuration
})
```

**In `MaliciousClient.html`:**
```html
<form id="attackForm" method="POST" action="http://localhost:8080/transfer">
    <!-- ... form fields -->
</form>
```

---

## Key Takeaway 💡

Building from scratch revealed that **web security isn't magic** — it's careful design.

- **Cookies** identify *who* you are
- **CSRF tokens** prove *where* the request came from
- **Limits and timeouts** protect against resource exhaustion
- **System design** isn't optional — it's survival

This project demonstrates that understanding security at the protocol level is essential for building robust, production-ready applications.

---

## Getting Started

1. Clone the repository
2. Run the .NET server: `dotnet run`
3. Open `LegitClient.html` in your browser
4. Try the legitimate flow, then open `MaliciousClient.html` to see CSRF protection in action
5. Toggle `ValidateCSRF` to observe the difference in behavior

---

## License

MIT
