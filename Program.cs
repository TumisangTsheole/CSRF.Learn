using System.Net;
using System.IO;
using System.Reflection;
using System.Diagnostics;
using System.Text.Json;

public class Program {
	public static void Main(String[] args){
		// Port will will listen on
		const int PORT = 8080;
		const String TOKEN = "123etctoken?=infinite";


		// Create the HttpListener object
		HttpListener listener = new();

		// Setup the prefixes (addresses which we will listen on)
		listener.Prefixes.Add($"http://localhost:{PORT}/transfer/");

		// Start listening for requests
		listener.Start();
		Console.WriteLine($"Server Started: Listening on port {PORT} | Press CTRL+C to exit the server.");

		System.IO.Stream output;
		while (true) // After one request is processed, start the porcess over again and wait for another one.
		{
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


		///////////////// Stream
		byte[] inputBuffer = new byte[request.ContentLength64];

		using (Stream input = request.InputStream)
		{
                int bytesRead = input.Read(inputBuffer, 0, inputBuffer.Length);

                // Print each byte as integer

                Console.WriteLine("---------------------------");
                Console.WriteLine("Request Payload Analysis");
                Console.WriteLine("---------------------------");
                Console.WriteLine("Bytes read: " + bytesRead);
                Console.WriteLine("---------------------------");
                Console.WriteLine("Raw bytes:");
                foreach (byte b in inputBuffer)
                {
                    Console.Write(b + " ");
                }
                Console.WriteLine();
                // Console.WriteLine("---------------------------");
                String body = System.Text.Encoding.UTF8.GetString(inputBuffer);
                Console.WriteLine("Decoded Payload: " + body+"\n");
                sw.Stop();

                // Print elapsed time
                Console.WriteLine($"Elapsed: {sw.ElapsedMilliseconds} ms");
                Console.WriteLine($"Elapsed (ticks): {sw.ElapsedTicks}");
                Console.WriteLine($"Elapsed (TimeSpan): {sw.Elapsed}");
                Console.WriteLine("---------------------------");



		}
		//////////////// Stream


		// Get the metadata type
		Type type = request.GetType();


		//------------------------- Using reflection, attempt to get the fields and properties of the request object
		// to see what is returned from client side

		// Get each request

		Console.WriteLine("\n---------------------------");
		Console.WriteLine("Request Headers");
		Console.WriteLine("---------------------------");
		foreach (PropertyInfo prop in type.GetProperties()){
			try{Console.WriteLine($"{prop.Name} = {prop.GetValue(request)}");} catch (Exception e){Console.WriteLine($"Exception: Skipped Field -> {prop.Name}");};
		}
		Console.WriteLine("\n---------------------------\nEND OF REQUEST");

		// Get each field
		// foreach (FieldInfo field in type.GetFields()){
		// 	try{Console.WriteLine($"{field.Name} = {field.GetValue(request)}");} catch (Exception e){Console.WriteLine("Exception-----------------------------------");};
		// }

		// Craft the response
		HttpListenerResponse response = context.Response;

		// Return HTML
		// string responseString = "<html><body><h1>Hello from your C# server!</h1></body></html>";
		string responseString;
		// For GET requests return a token
		if (request.HttpMethod == "GET"){
		    var token = new {token= "123etctoken?=infinite"};
			responseString = JsonSerializer.Serialize(token);
			Console.WriteLine(responseString);
		}
		else{
    		// Return TEXT
    		responseString = "Request Received Succesfully!";
		}

		// Convert the responseString into bytes
		byte[] buffer = System.Text.Encoding.UTF8.GetBytes(responseString);

		//foreach (byte byteString in buffer){ Console.WriteLine(buffer); }

		// Write the response to the output stream
		response.ContentLength64 = buffer.Length;
		output = response.OutputStream;
		output.Write(buffer, 0, buffer.Length);
		// Close the stream
		output.Close();
		}
	}
}
