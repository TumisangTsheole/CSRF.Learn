using System.Net;
using System.IO;
using System.Reflection;
using System.Diagnostics;
using System.Text.Json;

public class Program {
	public static void Main(String[] args){

		// Port the server  will listen on
		const int PORT = 8080;
		const String CSRF_TOKEN = "123etctokeninfinite";
		decimal accountBalance = 50000; // Simulating Bank Account Balance

		// ----------------- TOGGLE CSRF VALIDATION --------------------------------
		bool ValidateCSRF = true; // toggle this to check for CSRF or ignore it.
		// ----------------- TOGGLE CSRF VALIDATION --------------------------------

		// Create the HttpListener object
		HttpListener listener = new();

		// Setup the prefixes (addresses which we will listen on)
		listener.Prefixes.Add($"http://localhost:{PORT}/transfer/");

		// Start listening for requests
		listener.Start();
		Console.WriteLine($"Server Started: Listening on port {PORT} | Press CTRL+C to exit the server.");

		// Output stream
		System.IO.Stream output;

		while (true) {// After one request is processed, start the porcess over again and wait for another one.
    		// Wait for a request. There is a non-blocking version -> GetContextAsync()
    		// Will block the program and only run once when a request is recieved then the program will continue
    		HttpListenerContext context = listener.GetContext();

    		// Create stopwatch object
    		Stopwatch sw = new Stopwatch();
    		sw.Start();
    		// Process the request
    		HttpListenerRequest request = context.Request;
    		HttpListenerResponse responseContext = context.Response;

    		// Add CORS headers , set Allow Origin to null since the frontend is a static html file and the browser automatically sets it to null
            responseContext.AddHeader("Access-Control-Allow-Origin", "null");
            responseContext.AddHeader("Access-Control-Allow-Methods", "GET, POST, OPTIONS");
            responseContext.AddHeader("Access-Control-Allow-Headers", "Content-Type");
            responseContext.AddHeader("Access-Control-Allow-Credentials", "true");

    		// Reading the InputStream
    		byte[] inputBuffer = new byte[request.ContentLength64];
    		String body = "";
    		using (Stream input = request.InputStream)
    		{
                    int bytesRead = input.Read(inputBuffer, 0, inputBuffer.Length);

                    Console.WriteLine("---------------------------");
                    Console.WriteLine("Request Payload Analysis");
                    Console.WriteLine("---------------------------");
                    Console.WriteLine("Bytes read: " + bytesRead);
                    Console.WriteLine("---------------------------");
                    Console.WriteLine("Raw bytes:");
                    // Print each byte as integer
                    foreach (byte b in inputBuffer)
                    {
                        Console.Write(b + " ");
                    }
                    Console.WriteLine();
                    // Console.WriteLine("---------------------------");
                    body = System.Text.Encoding.UTF8.GetString(inputBuffer);
                    Console.WriteLine("Decoded Payload: " + body+"\n");
                    sw.Stop();

                    // Print elapsed time
                    Console.WriteLine($"Elapsed: {sw.ElapsedMilliseconds} ms");
                    Console.WriteLine($"Elapsed (ticks): {sw.ElapsedTicks}");
                    Console.WriteLine($"Elapsed (TimeSpan): {sw.Elapsed}");
                    Console.WriteLine("---------------------------");
    		}

    		// Get the metadata type
    		Type type = request.GetType();

    		Console.WriteLine("\n---------------------------");
    		Console.WriteLine("Request Headers");
    		Console.WriteLine("---------------------------");
    		//Using reflection, attempt to get the fields and properties of the request object
    		// to see what is returned from client side
    		// Get each request
    		foreach (PropertyInfo prop in type.GetProperties()){
    			try{Console.WriteLine($"{prop.Name} = {prop.GetValue(request)}");} catch (Exception){Console.WriteLine($"Exception: Skipped Field -> {prop.Name}");};
    		}
    		Console.WriteLine("\n---------------------------\nEND OF REQUEST");

    		// Craft the response
    		HttpListenerResponse response = context.Response;

    		// Return HTML
    		// string responseString = "<html><body><h1>Hello from your C# server!</h1></body></html>";
    		String responseString = "";
    		//For GET requests return a token
    		if (request.HttpMethod == "GET"){
    		    var token = new {token= CSRF_TOKEN, balance= accountBalance};
    			responseString = JsonSerializer.Serialize(token);
                Console.WriteLine("\nSuccess! [200 OK]: Returned CSRF Token");
    		}


    		if (request.HttpMethod == "POST"){
                String user_CSRFToken;
    		    try {
                    user_CSRFToken = body.Substring(11, 19);
                } catch (ArgumentOutOfRangeException){
                    Console.WriteLine("\nERROR [400 Forbidden]: Unrecognized or Missing CSRF Token");
                    user_CSRFToken = " ";
                }

    			if ( user_CSRFToken == CSRF_TOKEN || ValidateCSRF == false /*FOR TESTING PURPOSES ONLY*/){
          		    // Check CSRF_TOKEN
         			String? transferAmount = ExtractParameterValue(body, "amount", ValidateCSRF);
         			String? recipient = ExtractParameterValue(body, "to", ValidateCSRF);

                    // Subtract balance
         			accountBalance -= decimal.Parse(transferAmount);
                    responseString = $"<html><h2>Transfer Succesfull!</h2><br><p>R{transferAmount} has been succesfully transferred to {recipient}</p><br><h5>Your account balance is now: R {accountBalance}</h5></html>";
                    Console.WriteLine("\nSuccess! [202 Accepted]: Transfer Succesfull!");

    			} else { responseString = $"<html><h2>400 Forbidden</h2></html>"; }
    		}

    		// Convert the responseString into bytes
    		byte[] buffer = System.Text.Encoding.UTF8.GetBytes(responseString);

    		//foreach (byte byteString in buffer){ Console.WriteLine(buffer); }

    		// Write the response to the output stream
    		response.ContentLength64 = buffer.Length;
    		output = response.OutputStream;
    		output.Write(buffer, 0, buffer.Length);

    		// Close the OutputStream stream
    		output.Close();
    		}
    	}


    	static String? ExtractParameterValue(String body, String param, bool ValidateCSRF /*<-TESTING PURPOSES ONLY*/){
    	    String newbody = body + "&"; // Prevents unexpected caused by stage 2
    	    if (ValidateCSRF == false) newbody = "randomcsrf&"+newbody; // Inject random csrf so that we dont break
    		int paramLength = param.Length + 2; // What is the length of the String to search for | Plus '2' to include '&' and '='
    		String requestedString = "";

    		// Substring doesn't allow possible null values
    		int valueStart = -1;


    		// STAGE 1: Scan for the requested parameter (param) in the string (body)
    	    for (int s = 0; s < newbody.Length - 1; s++){
    			if (newbody.Substring(s, paramLength) == ("&"+param+"=")){
    			    valueStart = s+paramLength;
    				break;
    			} else { valueStart = -1;}
    		}
    		if (valueStart == -1) {
    		    throw new ArgumentException($"Parameter {param} was not found!");
    			return null;
    		}

    		// STAGE 2: Extract the value
    		for (int s = valueStart; s <= newbody.Length - 1; s++){
    		    // The '&' is what splits the paramters in the body and where the next parameter begins
                if (newbody[s] == '&'){
              		    requestedString = newbody.Substring(valueStart, (s-valueStart));
                        return requestedString;
                }

    		}
            return null;
    	}
}
