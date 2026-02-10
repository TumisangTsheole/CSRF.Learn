using System.Net;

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

		HttpListenerContext context = listener.GetContext();
	}
}
