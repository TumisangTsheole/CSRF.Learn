using System.Net;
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

		// Wait for a request. There is a non-blocking version -> GetContextAsync()
		// Will block the program and only run once when a request is recieved then the program will continue
		HttpListenerContext context = listener.GetContext();

		// Process the request
		HttpListenerRequest request = context.Request;

		// Get the metadata type
		Type type = request.GetType();

		foreach (PropertyInfo prop in type.GetProperties()){
			try{Console.WriteLine($"{prop.Name} = {prop.GetValue(request)}");} catch (Exception e){Console.WriteLine("Exception-----------------------------------");};
		}

/*		foreach (FieldInfo field in type.GetFields()){
			Console.WriteLine($"{field.Name} = {field.GetValue(request)}");
		}
*/
		// Craft the response
		HttpListenerResponse response = context.Response;

		string responseString = "<html><body><h1>Hello from your C# server!</h1></body></html>";

		// Convert the responseString into bytes
		byte[] buffer = System.Text.Encoding.UTF8.GetBytes(responseString);

		//foreach (byte byteString in buffer){ Console.WriteLine(buffer); }
		
		// Write the response to the output stream
		response.ContentLength64 = buffer.Length;
		System.IO.Stream output = response.OutputStream;
		output.Write(buffer, 0, buffer.Length);

		// Close the stream
		output.Close();
	}
}
