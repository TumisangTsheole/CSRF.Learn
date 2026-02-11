using System.Net;
using System.IO;
using System.Reflection;

public class Program {
	public static void Main(String[] args){
		// Port will will listen on
		const int PORT = 8080;

		// Create the HttpListener object
		HttpListener listener = new();

		// Setup the prefixes (addresses which we will listen on)
		listener.Prefixes.Add($"http://localhost:{PORT}/");

		// Start listening for requests
		listener.Start();
		Console.WriteLine($"Server Started: Listening on port {PORT}");

		System.IO.Stream output;
		while (true)
		{// Wait for a request. There is a non-blocking version -> GetContextAsync()
		// Will block the program and only run once when a request is recieved then the program will continue
		HttpListenerContext context = listener.GetContext();

		// Process the request
		HttpListenerRequest request = context.Request;

		///////////////// Stream
		byte[] inputBuffer = new byte[request.ContentLength64];

		using (Stream input = request.InputStream)
		{
                int bytesRead = input.Read(inputBuffer, 0, inputBuffer.Length);
                Console.WriteLine("Bytes read: " + bytesRead);

                // Print each byte as integer
                Console.WriteLine("Raw bytes:");
                foreach (byte b in inputBuffer)
                {
                    Console.Write(b + " ");
                }
                Console.WriteLine();

                String body = System.Text.Encoding.UTF8.GetString(inputBuffer);
                Console.WriteLine("Decoded string: " + body);



		}
		//////////////// Stream


		// Get the metadata type
		Type type = request.GetType();

		foreach (PropertyInfo prop in type.GetProperties()){
		//	try{Console.WriteLine($"{prop.Name} = {prop.GetValue(request)}");} catch (Exception e){Console.WriteLine("Exception-----------------------------------");};
		}

		foreach (FieldInfo field in type.GetFields()){
			//try{Console.WriteLine($"{field.Name} = {field.GetValue(request)}");} catch (Exception e){Console.WriteLine("Exception-----------------------------------");};
		}

		// Craft the response
		HttpListenerResponse response = context.Response;

		// string responseString = "<html><body><h1>Hello from your C# server!</h1></body></html>";
		string responseString = "Hello World";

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
//Protocol version
//
