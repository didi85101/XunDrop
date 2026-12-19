using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Security;
using System.Net.Sockets;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

[assembly: RuntimeCompatibility(WrapNonExceptionThrows = true)]
[assembly: CompilationRelaxations(8)]
[assembly: AssemblyInformationalVersion("3.0.2 Pro")]
[assembly: AssemblyProduct("熙俊快传 · XunDrop 3.0.2 Pro")]
[assembly: AssemblyTitle("熙俊快传 · XunDrop 3.0.2 Pro")]
[assembly: AssemblyVersion("3.0.2.0")]
namespace LanDisk
{
	internal static class Program
	{
		[DllImport("user32.dll")]
		private static extern bool SetProcessDPIAware();

		[DllImport("kernel32.dll", EntryPoint = "LoadLibraryW", SetLastError = true, CharSet = CharSet.Unicode)]
		private static extern IntPtr LoadLibrary30(string path);

		[DllImport("kernel32.dll", EntryPoint = "SetDllDirectoryW", SetLastError = true, CharSet = CharSet.Unicode)]
		private static extern bool SetDllDirectory30(string path);

		private static string _nativeDir30;

		private static void EmbedLog30(string message)
		{
			try { File.AppendAllText(Path.Combine(Path.GetTempPath(), "xundrop-embed30.log"), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " " + message + "\r\n"); }
			catch { }
		}

		internal static void PreloadWebViewNative30()
		{
			try
			{
				Assembly self = Assembly.GetExecutingAssembly();
				const string resourceName = "WebView2Loader.dll";
				using (Stream input = self.GetManifestResourceStream(resourceName))
				{
					if (input == null)
					{
						EmbedLog30("native resource missing");
						return;
					}
					string dir = Path.Combine(Path.GetTempPath(), "XunDrop-V3-Native", input.Length.ToString(CultureInfo.InvariantCulture));
					Directory.CreateDirectory(dir);
					string file = Path.Combine(dir, resourceName);
					if (!File.Exists(file) || new FileInfo(file).Length != input.Length)
					{
						byte[] buffer = new byte[input.Length];
						int offset = 0;
						while (offset < buffer.Length)
						{
							int n = input.Read(buffer, offset, buffer.Length - offset);
							if (n <= 0) break;
							offset += n;
						}
						File.WriteAllBytes(file, buffer);
					}
					_nativeDir30 = dir;
					SetDllDirectory30(dir);
					IntPtr handle = LoadLibrary30(file);
					if (handle == IntPtr.Zero)
						EmbedLog30("LoadLibrary failed: " + Marshal.GetLastWin32Error() + " file=" + file);
				}
			}
			catch (Exception ex) { EmbedLog30(ex.ToString()); }
		}

		private static void InstallEmbeddedAssemblies30()
		{
			AppDomain.CurrentDomain.AssemblyResolve += delegate(object sender, ResolveEventArgs args)
			{
				try
				{
					string resourceName = new AssemblyName(args.Name).Name + ".dll";
					Assembly self = Assembly.GetExecutingAssembly();
					using (Stream input = self.GetManifestResourceStream(resourceName))
					{
						if (input == null) return null;
						byte[] buffer = new byte[input.Length];
						int read = 0;
						while (read < buffer.Length)
						{
							int n = input.Read(buffer, read, buffer.Length - read);
							if (n <= 0) break;
							read += n;
						}
						return Assembly.Load(buffer);
					}
				}
				catch (Exception ex)
				{
					EmbedLog30("AssemblyResolve failed for " + args.Name + ": " + ex);
					return null;
				}
			};
			PreloadWebViewNative30();
		}

		[STAThread]
		private static void Main(string[] args)
		{
			InstallEmbeddedAssemblies30();
            // Older .NET Framework defaults may omit TLS 1.2, including for peer status checks.
            if(ServicePointManager.SecurityProtocol!=0)ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
			try
			{
				SetProcessDPIAware();
			}
			catch
			{
			}
			if (args != null && args.Length == 1 && args[0] == "--trust")
			{
				Application.EnableVisualStyles();
				Tls.Import();
				return;
			}
			bool flag = args != null && args.Any((string a) => a == "--reconnect" || a == "-r");
			bool createdNew;
			Mutex obj2 = new Mutex(true, "app.landisk.win.v4", out createdNew);
			if (!createdNew)
			{
				if (!flag)
				{
					MessageBox.Show("熙俊快传已经在运行了。", "熙俊快传", MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
				}
				return;
			}
			Application.EnableVisualStyles();
			Application.SetCompatibleTextRenderingDefault(false);
			MainForm mainForm = new MainForm(flag);
			if (flag)
			{
				mainForm.FormClosed += delegate
				{
					Application.ExitThread();
				};
				mainForm.StartInTray();
				Application.Run();
				GC.KeepAlive(mainForm);
			}
			else
			{
				Application.Run(mainForm);
			}
			GC.KeepAlive(obj2);
		}
	}
	internal class Config
	{
		public readonly VisitorGate Visitors = new VisitorGate();

		public string DeviceId = "";

		public string Name = Environment.MachineName;

		public string Share = "";

		public List<string> Shares = new List<string>();

		public bool AllowWrite = true;

		public string Password = "";

		public bool Running;

		public bool Autostart;

		public bool Topmost;

		public string SaveFolder8 = "";
        public string LastIp = "";

		public int LastPort = 8422;

		public string LastShare = "";

		public List<string> Manual = new List<string>();

		public Dictionary<string, string> PeerPw = new Dictionary<string, string>();

		public Dictionary<string, string> PeerRemarks29 = new Dictionary<string, string>();

		public Dictionary<string, string> PeerNicks29 = new Dictionary<string, string>();

		private static string Path()
		{
			return System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "LanDisk", "config.json");
		}

		public static Config Load()
		{
			Config config = new Config();
			try
			{
				string path = Path();
				if (File.Exists(path))
				{
					Dictionary<string, object> dictionary = MiniJson.Parse(File.ReadAllText(path, Encoding.UTF8)) as Dictionary<string, object>;
					if (dictionary != null)
					{
						config.DeviceId = Str(dictionary, "device_id", config.DeviceId);
						config.Name = Str(dictionary, "name", Environment.MachineName);
						config.Share = Str(dictionary, "share", "");
						config.Password = Str(dictionary, "password", "");
						config.AllowWrite = Bool(dictionary, "allow_write", true);
						config.Shares = StrList(dictionary, "shares");
						config.Running = Bool(dictionary, "running", false);
						config.SaveFolder8=Str(dictionary,"save_folder8","");
                        config.LastIp = Str(dictionary, "last_ip", "");
						config.LastPort = (int)Num(dictionary, "last_port", 8422L);
						config.LastShare = Str(dictionary, "last_share", "");
						object value;
						if (dictionary.TryGetValue("manual", out value) && value is List<object>)
						{
							config.Manual = (from x in value as List<object>
								select x as string into x
								where !string.IsNullOrEmpty(x)
								select x).ToList();
						}
						object value2;
						if (dictionary.TryGetValue("peer_pw", out value2) && value2 is Dictionary<string, object>)
						{
							foreach (KeyValuePair<string, object> item in (Dictionary<string, object>)value2)
							{
								if (item.Value is string && !string.IsNullOrEmpty((string)item.Value))
								{
									config.PeerPw[item.Key] = (string)item.Value;
								}
							}
						}
						LoadStringMap29(dictionary, "peer_remarks29", config.PeerRemarks29);
						LoadStringMap29(dictionary, "peer_nicks29", config.PeerNicks29);
					}
				}
				if (string.IsNullOrEmpty(config.DeviceId))
				{
					config.DeviceId = Guid.NewGuid().ToString("N");
				}
				if (string.IsNullOrEmpty(config.Name))
				{
					config.Name = Environment.MachineName;
				}
				if (config.Manual == null)
				{
					config.Manual = new List<string>();
				}
			}
			catch
			{
			}
			return config;
		}

		private static string Str(Dictionary<string, object> o, string k, string d)
		{
			object value;
			if (o.TryGetValue(k, out value) && value is string)
			{
				return (string)value;
			}
			return d;
		}

		private static void LoadStringMap29(Dictionary<string, object> o, string key, Dictionary<string, string> target)
		{
			object raw;
			if (!o.TryGetValue(key, out raw)) return;
			Dictionary<string, object> map = raw as Dictionary<string, object>;
			if (map == null) return;
			foreach (KeyValuePair<string, object> item in map)
			{
				string value = item.Value as string;
				if (!string.IsNullOrWhiteSpace(value) && !string.IsNullOrWhiteSpace(item.Key))
					target[item.Key] = value.Trim();
			}
		}

		private static bool Bool(Dictionary<string, object> o, string k, bool d)
		{
			object value;
			if (o.TryGetValue(k, out value))
			{
				if (value is bool)
				{
					return (bool)value;
				}
				if (value is long)
				{
					return (long)value != 0;
				}
			}
			return d;
		}

		private static List<string> StrList(Dictionary<string, object> o, string k)
		{
			List<string> list = new List<string>();
			object value;
			if (o.TryGetValue(k, out value))
			{
				List<object> list2 = value as List<object>;
				if (list2 != null)
				{
					foreach (object item in list2)
					{
						string text = item as string;
						if (!string.IsNullOrEmpty(text))
						{
							list.Add(text);
						}
					}
				}
			}
			return list;
		}

		private static long Num(Dictionary<string, object> o, string k, long d)
		{
			object value;
			if (o.TryGetValue(k, out value))
			{
				if (value is long)
				{
					return (long)value;
				}
				if (value is bool)
				{
					return ((bool)value) ? 1 : 0;
				}
			}
			return d;
		}

		public List<string> Folders()
		{
			List<string> list = new List<string>();
			for (int i = 0; i < Shares.Count; i++)
			{
				string text = (Shares[i] ?? "").Trim();
				if (text.Length == 2 && text[1] == ':')
				{
					text += "\\";
				}
				if (!Lan.LocalPath(text))
				{
					continue;
				}
				bool flag = false;
				for (int j = 0; j < list.Count; j++)
				{
					if (string.Equals(list[j], text, StringComparison.OrdinalIgnoreCase))
					{
						flag = true;
						break;
					}
				}
				if (!flag)
				{
					list.Add(text);
				}
			}
			if (list.Count == 0 && !string.IsNullOrEmpty(Share) && Lan.LocalPath(Share))
			{
				list.Add(Share);
			}
			return list;
		}

		public string FirstFolder()
		{
			List<string> list = Folders();
			if (list.Count <= 0)
			{
				return "";
			}
			return list[0];
		}

		public void SetFolders(List<string> list)
		{
			Shares = new List<string>(list);
			Share = ((Shares.Count > 0) ? Shares[0] : "");
		}

		private static void AppendStringMap29(StringBuilder sb, string key, Dictionary<string, string> map)
		{
			sb.Append("  ").Append(MiniJson.Q(key)).Append(": {");
			int i = 0;
			foreach (KeyValuePair<string, string> item in map)
			{
				if (i++ > 0) sb.Append(", ");
				sb.Append(MiniJson.Q(item.Key)).Append(": ").Append(MiniJson.Q(item.Value));
			}
			sb.Append("}");
		}

		public void Save()
		{
			try
			{
				string directoryName = System.IO.Path.GetDirectoryName(Path());
				if (!Directory.Exists(directoryName))
				{
					Directory.CreateDirectory(directoryName);
				}
				StringBuilder stringBuilder = new StringBuilder();
				stringBuilder.Append("{\n");
				stringBuilder.Append("  \"device_id\": ").Append(MiniJson.Q(DeviceId)).Append(",\n");
				stringBuilder.Append("  \"name\": ").Append(MiniJson.Q(Name)).Append(",\n");
				stringBuilder.Append("  \"share\": ").Append(MiniJson.Q(Share)).Append(",\n");
				stringBuilder.Append("  \"shares\": [");
				for (int i = 0; i < Shares.Count; i++)
				{
					if (i > 0)
					{
						stringBuilder.Append(", ");
					}
					stringBuilder.Append(MiniJson.Q(Shares[i]));
				}
				stringBuilder.Append("],\n");
				stringBuilder.Append("  \"allow_write\": ").Append(AllowWrite ? "true" : "false").Append(",\n");
				stringBuilder.Append("  \"password\": ").Append(MiniJson.Q(Password)).Append(",\n");
				stringBuilder.Append("  \"running\": ").Append(Running ? "true" : "false").Append(",\n");
				stringBuilder.Append("  \"autostart\": ").Append(Autostart ? "true" : "false").Append(",\n");
				stringBuilder.Append("  \"topmost\": ").Append(Topmost ? "true" : "false").Append(",\n");
				stringBuilder.Append("  \"save_folder8\": ").Append(MiniJson.Q(SaveFolder8)).Append(",\n");
                stringBuilder.Append("  \"last_ip\": ").Append(MiniJson.Q(LastIp)).Append(",\n");
				stringBuilder.Append("  \"last_port\": ").Append(LastPort).Append(",\n");
				stringBuilder.Append("  \"last_share\": ").Append(MiniJson.Q(LastShare)).Append(",\n");
				stringBuilder.Append("  \"manual\": [");
				for (int j = 0; j < Manual.Count; j++)
				{
					if (j > 0)
					{
						stringBuilder.Append(", ");
					}
					stringBuilder.Append(MiniJson.Q(Manual[j]));
				}
				stringBuilder.Append("],\n");
				stringBuilder.Append("  \"peer_pw\": {");
				int num = 0;
				foreach (KeyValuePair<string, string> item in PeerPw)
				{
					if (num++ > 0)
					{
						stringBuilder.Append(", ");
					}
					stringBuilder.Append(MiniJson.Q(item.Key)).Append(": ").Append(MiniJson.Q(item.Value));
				}
				stringBuilder.Append("},\n");
				AppendStringMap29(stringBuilder, "peer_remarks29", PeerRemarks29);
				stringBuilder.Append(",\n");
				AppendStringMap29(stringBuilder, "peer_nicks29", PeerNicks29);
				stringBuilder.Append("\n}");
				File.WriteAllText(Path(), stringBuilder.ToString(), new UTF8Encoding(false));
			}
			catch
			{
			}
		}
	}
	internal class MiniJson
	{
		public static string Q(string s)
		{
			if (s == null)
			{
				return "\"\"";
			}
			StringBuilder stringBuilder = new StringBuilder("\"");
			foreach (char c in s)
			{
				switch (c)
				{
				case '"':
					stringBuilder.Append("\\\"");
					continue;
				case '\\':
					stringBuilder.Append("\\\\");
					continue;
				case '\n':
					stringBuilder.Append("\\n");
					continue;
				case '\r':
					stringBuilder.Append("\\r");
					continue;
				case '\t':
					stringBuilder.Append("\\t");
					continue;
				}
				if (c < ' ')
				{
					StringBuilder stringBuilder2 = stringBuilder.Append("\\u");
					int num = c;
					stringBuilder2.Append(num.ToString("x4"));
				}
				else
				{
					stringBuilder.Append(c);
				}
			}
			stringBuilder.Append("\"");
			return stringBuilder.ToString();
		}

		public static object Parse(string s)
		{
			int i = 0;
			return Val(s, ref i);
		}

		private static void Ws(string s, ref int i)
		{
			while (i < s.Length && char.IsWhiteSpace(s[i]))
			{
				i++;
			}
		}

		private static object Val(string s, ref int i)
		{
			Ws(s, ref i);
			if (i >= s.Length)
			{
				return null;
			}
			switch (s[i])
			{
			case '{':
			{
				Dictionary<string, object> dictionary = new Dictionary<string, object>();
				i++;
				Ws(s, ref i);
				if (i < s.Length && s[i] == '}')
				{
					i++;
					return dictionary;
				}
				while (i < s.Length)
				{
					Ws(s, ref i);
					string key = Str(s, ref i);
					Ws(s, ref i);
					if (i < s.Length && s[i] == ':')
					{
						i++;
					}
					object value = Val(s, ref i);
					dictionary[key] = value;
					Ws(s, ref i);
					if (i < s.Length && s[i] == ',')
					{
						i++;
						continue;
					}
					if (i < s.Length && s[i] == '}')
					{
						i++;
					}
					break;
				}
				return dictionary;
			}
			case '[':
			{
				List<object> list = new List<object>();
				i++;
				Ws(s, ref i);
				if (i < s.Length && s[i] == ']')
				{
					i++;
					return list;
				}
				while (i < s.Length)
				{
					object item = Val(s, ref i);
					list.Add(item);
					Ws(s, ref i);
					if (i < s.Length && s[i] == ',')
					{
						i++;
						continue;
					}
					if (i < s.Length && s[i] == ']')
					{
						i++;
					}
					break;
				}
				return list;
			}
			case '"':
				return Str(s, ref i);
			default:
			{
				if (i + 4 <= s.Length && s.Substring(i, 4) == "true")
				{
					i += 4;
					return true;
				}
				if (i + 5 <= s.Length && s.Substring(i, 5) == "false")
				{
					i += 5;
					return false;
				}
				if (i + 4 <= s.Length && s.Substring(i, 4) == "null")
				{
					i += 4;
					return null;
				}
				int num = i;
				while (i < s.Length && "-+.eE0123456789".IndexOf(s[i]) >= 0)
				{
					i++;
				}
				long result;
				if (long.TryParse(s.Substring(num, i - num), out result))
				{
					return result;
				}
				return null;
			}
			}
		}

		private static string Str(string s, ref int i)
		{
			if (i >= s.Length || s[i] != '"')
			{
				return "";
			}
			i++;
			StringBuilder stringBuilder = new StringBuilder();
			while (i < s.Length)
			{
				char c = s[i];
				switch (c)
				{
				case '"':
					i++;
					break;
				case '\\':
				{
					i++;
					if (i >= s.Length)
					{
						break;
					}
					char c2 = s[i];
					if (c2 == 'n')
					{
						stringBuilder.Append('\n');
					}
					else if (c2 == 'r')
					{
						stringBuilder.Append('\r');
					}
					else if (c2 == 't')
					{
						stringBuilder.Append('\t');
					}
					else if (c2 == 'u' && i + 4 < s.Length)
					{
						int result;
						if (int.TryParse(s.Substring(i + 1, 4), NumberStyles.HexNumber, null, out result))
						{
							stringBuilder.Append((char)result);
						}
						i += 4;
					}
					else
					{
						stringBuilder.Append(c2);
					}
					i++;
					continue;
				}
				default:
					stringBuilder.Append(c);
					i++;
					continue;
				}
				break;
			}
			return stringBuilder.ToString();
		}
	}
	internal static class Util
	{
		private static string _ipCache;

		private static DateTime _ipAt = DateTime.MinValue;

		private static readonly object _ipLock = new object();

		[DllImport("psapi.dll")]
		private static extern bool EmptyWorkingSet(IntPtr hProcess);

		public static void TrimMemory()
		{
			try
			{
				GC.Collect();
				GC.WaitForPendingFinalizers();
				GC.Collect();
				EmptyWorkingSet(Process.GetCurrentProcess().Handle);
			}
			catch
			{
			}
		}

		public static void SetLowPriority(bool low)
		{
			try
			{
				Process.GetCurrentProcess().PriorityClass = (low ? ProcessPriorityClass.BelowNormal : ProcessPriorityClass.Normal);
			}
			catch
			{
			}
		}

		public static string LocalIP(bool refresh = false)
		{
			lock (_ipLock)
			{
				if (!refresh && _ipCache != null && (DateTime.Now - _ipAt).TotalSeconds < 60.0)
				{
					return _ipCache;
				}
			}
			string text = DetectIP();
			lock (_ipLock)
			{
				_ipCache = text;
				_ipAt = DateTime.Now;
				return text;
			}
		}

		private static string DetectIP()
		{
			string result = "127.0.0.1";
			int num = -1;
			try
			{
				NetworkInterface[] allNetworkInterfaces = NetworkInterface.GetAllNetworkInterfaces();
				foreach (NetworkInterface networkInterface in allNetworkInterfaces)
				{
					if (networkInterface.OperationalStatus != OperationalStatus.Up)
					{
						continue;
					}
					NetworkInterfaceType networkInterfaceType = networkInterface.NetworkInterfaceType;
					if (networkInterfaceType == NetworkInterfaceType.Loopback || networkInterfaceType == NetworkInterfaceType.Tunnel)
					{
						continue;
					}
					try
					{
						IPInterfaceProperties iPProperties = networkInterface.GetIPProperties();
						int num2 = 0;
						foreach (GatewayIPAddressInformation gatewayAddress in iPProperties.GatewayAddresses)
						{
							if (gatewayAddress.Address.AddressFamily == AddressFamily.InterNetwork && !gatewayAddress.Address.Equals(IPAddress.Any))
							{
								num2 = 8;
							}
						}
						if (networkInterfaceType == NetworkInterfaceType.Wireless80211 || networkInterfaceType == NetworkInterfaceType.Ethernet)
						{
							num2 += 2;
						}
						foreach (UnicastIPAddressInformation unicastAddress in iPProperties.UnicastAddresses)
						{
							IPAddress address = unicastAddress.Address;
							if (Lan.Private(address) && (networkInterfaceType == NetworkInterfaceType.Ethernet || networkInterfaceType == NetworkInterfaceType.Wireless80211))
							{
								byte[] addressBytes = address.GetAddressBytes();
								bool flag = addressBytes[0] == 10 || (addressBytes[0] == 172 && addressBytes[1] >= 16 && addressBytes[1] <= 31) || (addressBytes[0] == 192 && addressBytes[1] == 168);
								int num3 = ((addressBytes[0] != 169 || addressBytes[1] != 254) ? (1 + num2 + (flag ? 4 : 0)) : 0);
								if (num3 > num)
								{
									num = num3;
									result = address.ToString();
								}
							}
						}
					}
					catch (NetworkInformationException)
					{
					}
				}
			}
			catch
			{
			}
			return result;
		}

		public static string FreeDrive()
		{
			string text = "ZYXWVUTSRQPONMLKJIHGFED";
			foreach (char c in text)
			{
				if (c != 'C')
				{
					string path = c + ":\\";
					if (!Environment.GetLogicalDrives().Contains(path,StringComparer.OrdinalIgnoreCase))
					{
						return c + ":";
					}
				}
			}
			return null;
		}

		public static Proc RunProc(string exe, string arguments, int timeoutMs)
		{
			Proc proc = new Proc();
			try
			{
				ProcessStartInfo processStartInfo = new ProcessStartInfo();
				processStartInfo.FileName = exe;
				processStartInfo.Arguments = arguments;
				processStartInfo.UseShellExecute = false;
				processStartInfo.CreateNoWindow = true;
				processStartInfo.RedirectStandardOutput = true;
				processStartInfo.RedirectStandardError = true;
				processStartInfo.StandardOutputEncoding = Encoding.GetEncoding(936);
				processStartInfo.StandardErrorEncoding = Encoding.GetEncoding(936);
				using (Process process = Process.Start(processStartInfo))
				{
					string text = process.StandardOutput.ReadToEnd();
					string text2 = process.StandardError.ReadToEnd();
					if (!process.WaitForExit(timeoutMs))
					{
						try
						{
							process.Kill();
						}
						catch
						{
						}
						proc.TimedOut = true;
					}
					proc.ExitCode = (process.HasExited ? process.ExitCode : (-1));
					proc.Output = (text + " " + text2).Trim();
				}
			}
			catch (Exception ex)
			{
				proc.ExitCode = -1;
				proc.Output = ex.Message;
			}
			return proc;
		}

		public static bool EnsureFirewallRules()
		{
			try
			{
				RunProc("netsh", "advfirewall firewall delete rule name=\"LanDisk UDP\"", 6000);
				Proc proc = RunProc("netsh", "advfirewall firewall add rule name=\"LanDisk UDP\" dir=in action=allow protocol=UDP localport=52739 profile=private remoteip=localsubnet", 8000);
				RunProc("netsh", "advfirewall firewall delete rule name=\"LanDisk TCP\"", 6000);
				Proc proc2 = RunProc("netsh", "advfirewall firewall add rule name=\"LanDisk TCP\" dir=in action=allow protocol=TCP localport=8422-8441 profile=private remoteip=localsubnet", 8000);
				return proc.ExitCode == 0 && proc2.ExitCode == 0;
			}
			catch
			{
				return false;
			}
		}

		public static bool ProbeTcp(string ip, int port, int ms)
		{
			try
			{
				if (!Lan.OnLink(ip))
				{
					return false;
				}
				TcpClient tcpClient = new TcpClient();
				tcpClient.Client.Ttl = 1;
				IAsyncResult asyncResult = tcpClient.BeginConnect(IPAddress.Parse(ip), port, null, null);
				if (asyncResult.AsyncWaitHandle.WaitOne(ms, false) && tcpClient.Connected)
				{
					tcpClient.Close();
					return true;
				}
				tcpClient.Close();
			}
			catch
			{
			}
			return false;
		}
	}
	internal class Proc
	{
		public int ExitCode = -1;

		public string Output = "";

		public bool TimedOut;
	}
	internal class PeerItem
	{
        public PeerItem CopyR3(){return (PeerItem)MemberwiseClone();}
		public string Name = "";

		public string Ip = "";

		public int Port = 8422;

		public string Share = "";

		public bool Online;

		public bool Manual;
        public bool Plain276, Announced, CheckedPort, LegacyMac;
        public bool ServiceRunning = true;
        public bool Sharing;
        public bool RunningKnown276;
        public DateTime StateAt = DateTime.MinValue;

		public override string ToString()
		{
			return Name;
		}
	}
	internal class PeerState276
	{
		public bool Running = true;
		public bool Sharing;
		public string Share = "";
		public DateTime At = DateTime.Now;
	}
	internal class Discovery : IDisposable
	{
		static readonly string AdapterR3=Environment.GetEnvironmentVariable("XUNDROP_TEST_ADAPTER")??"";
        public static readonly int UdpPort = AdapterR3==""?52739:52740;

		public volatile int AdvertisePort = 8422;
        public volatile bool Plain276;
        private void Broadcast276(){
            if(_udp==null)return;
            var local=new HashSet<string>();
            foreach(var card in NetworkInterface.GetAllNetworkInterfaces()){
                if(card.OperationalStatus!=OperationalStatus.Up||(card.NetworkInterfaceType!=NetworkInterfaceType.Ethernet&&card.NetworkInterfaceType!=NetworkInterfaceType.Wireless80211))continue;
                foreach(var addr in card.GetIPProperties().UnicastAddresses){
                    if(!Lan.Private(addr.Address)||addr.IPv4Mask==null)continue;
                    string ip=addr.Address.ToString();
                    var bits=addr.Address.GetAddressBytes();var mask=addr.IPv4Mask.GetAddressBytes();
                    if(mask[0]!=255||mask[3]>=254)continue;
                    for(int i=0;i<4;i++)bits[i]=(byte)(bits[i]|(~mask[i]));
                    if(AdapterR3!=""&&ip!=AdapterR3)continue;
                    if(!local.Add(ip))continue;
                    try{var data=BuildAnnounce(ip);_udp.Send(data,data.Length,new IPEndPoint(new IPAddress(bits),UdpPort));}catch{}
                }
            }
            if(AdapterR3!="")return;var msg=BuildAnnounce();try{_udp.Send(msg,msg.Length,new IPEndPoint(IPAddress.Broadcast,UdpPort));}catch{}
        }

		private UdpClient _udp;

		private Thread _rx;

		private Thread _tx;

		private Dictionary<string, PeerItem> _map = new Dictionary<string, PeerItem>();

		private Dictionary<string, DateTime> _seen = new Dictionary<string, DateTime>();

		private volatile string _myIp = "";

		private Config _cfg;

		private bool _alive = true;

		private Dictionary<string, DateTime> _replied = new Dictionary<string, DateTime>();

		public volatile bool Idle;

		private Dictionary<string, bool> _probe = new Dictionary<string, bool>();
		private Dictionary<string, PeerState276> _states = new Dictionary<string, PeerState276>();

		private AutoResetEvent _probeWake = new AutoResetEvent(false);

		private Thread _pb;

		public void UpdateAddress(string address)
		{
			_myIp = address;
			PokeNow();
		}

		public Discovery(Config cfg,int port=8422)
		{
            AdvertisePort=port;
			_cfg = cfg;
			_myIp = Util.LocalIP();
			try
			{
				_udp = new UdpClient();
				_udp.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
				_udp.Client.Bind(new IPEndPoint(IPAddress.Any, UdpPort));
				_udp.EnableBroadcast = true;
				_udp.Ttl = 1;
			}
			catch
			{
				_udp = null;
			}
			_rx = new Thread(RxLoop);
			_rx.IsBackground = true;
			_rx.Start();
			_tx = new Thread(TxLoop);
			_tx.IsBackground = true;
			_tx.Start();
			_pb = new Thread(ProbeLoop);
			_pb.IsBackground = true;
			_pb.Start();
		}

		public void RecheckNow()
		{
			try
			{
				_probeWake.Set();
			}
			catch
			{
			}
		}

		public void PokeNow()
		{
			ThreadPool.QueueUserWorkItem(delegate
			{
				try
				{
					Broadcast276();
                    var known=new HashSet<string>(_cfg.Manual.Select(p=>p.Split(':')[0]));
                    known.Add(_cfg.LastIp);
                    lock(_map)foreach(var addr in _map.Keys)known.Add(addr);
                    foreach(string addr in known){
                        if(string.IsNullOrEmpty(addr)||addr==_myIp||!Lan.OnLink(addr)||addr=="127.0.0.1")continue;
                        try{if(AdapterR3!="")return;var msg=BuildAnnounce();_udp.Send(msg,msg.Length,new IPEndPoint(IPAddress.Parse(addr),UdpPort));}catch{}
                    }
                }catch
				{
				}
				try
				{
					_probeWake.Set();
				}
				catch
				{
				}
			});
		}

		private void QueryRemoteState276(string ip,int port,bool plain)
		{
			try
			{
				var request=Lan.State(ip,port,plain);
                if(!plain) request.ServerCertificateValidationCallback=RemoteWeb30.PeerCertificate28(request.RequestUri);
				request.Timeout=1100;
				request.ReadWriteTimeout=1100;
				using(var response=request.GetResponse())
				using(var reader=new StreamReader(response.GetResponseStream(),Encoding.UTF8))
				{
					var state=MiniJson.Parse(reader.ReadToEnd()) as Dictionary<string,object>;
					if(state==null)return;
					bool running=false;
					object runningValue;
					if(state.TryGetValue("running",out runningValue)&&runningValue is bool)running=(bool)runningValue;
					string share="";
					object shareValue;
					if(state.TryGetValue("shareName",out shareValue))share=shareValue as string;
					if(string.IsNullOrWhiteSpace(share)&&state.TryGetValue("share",out shareValue))share=shareValue as string;
					share=(share??"").Trim();
					bool sharing=running&&share.Length>0&&share!="未设置共享文件夹";
					lock(_states)
					{
						_states[ip+":"+port]=new PeerState276{
							Running=running,
							Sharing=sharing,
							Share=sharing?share:"",
							At=DateTime.Now
						};
					}
				}
			}
			catch
			{
			}
		}

		private void ProbeLoop()
		{
			while (_alive)
			{
				try
				{
					List<string> list = new List<string>();
					try
					{
						list.AddRange(_cfg.Manual);
                        lock(_map)foreach(var p in _map.Values)list.Add(p.Ip+":"+p.Port);
                        if(!string.IsNullOrEmpty(_cfg.LastIp))list.Add(_cfg.LastIp+":"+_cfg.LastPort);
					}
					catch
					{
					}
					foreach (string item in list.Distinct())
					{
						if (!_alive)
						{
							break;
						}
						string text = item;
						int result = 8422;
						int num = item.LastIndexOf(':');
						if (num > 0)
						{
							text = item.Substring(0, num);
							int.TryParse(item.Substring(num + 1), out result);
						}
						bool flag = result>0 && result<=65535 && Lan.OnLink(text) && Util.ProbeTcp(text,result,1300);
                        lock (_probe)
						{
							_probe[text + ":" + result] = flag;
						}
						if(flag)
						{
							bool knownPlain=false;
							lock(_map)
							{
								foreach(var mapped in _map.Values)
								{
									if(mapped.Ip==text&&mapped.Port==result){knownPlain=mapped.Plain276;break;}
								}
							}
							QueryRemoteState276(text,result,knownPlain);
						}
					}
				}
				catch
				{
				}
				try
				{
					_probeWake.WaitOne(Idle ? 4500 : 1400, false);
				}
				catch
				{
				}
			}
		}

		public void SetConfig(Config cfg)
		{
			_cfg = cfg;
		}

		private byte[] BuildAnnounce(string adapter=null)
		{
			string firstFolder = "";
			try { firstFolder = (_cfg.FirstFolder() ?? "").Trim(); } catch { firstFolder = ""; }
			string announcedShare = (_cfg.Running && firstFolder.Length > 0)
				? Path.GetFileName(firstFolder.TrimEnd('\\'))
				: "";
			return Encoding.UTF8.GetBytes("{\"app\":\"landisk\",\"name\":" + MiniJson.Q(_cfg.Name) + ",\"ip\":\"" + (adapter??_myIp) + "\",\"port\":" + AdvertisePort + ",\"protocol\":\""+(Plain276?"http":"https")+"\",\"running\":" + (_cfg.Running ? "true" : "false") + ",\"share\":" + MiniJson.Q(announcedShare) + ",\"os\":\"windows\",\"v\":4}");
		}

		private void TxLoop()
		{
			int num = 0;
			while (_alive)
			{
				try
				{
					Broadcast276();
				}
				catch
				{
				}
				Thread.Sleep((num < 6) ? 1200 : (Idle ? 6000 : 3500));
				num++;
			}
		}

		private void RxLoop()
		{
			if (_udp == null)
			{
				return;
			}
			while (_alive)
			{
				try
				{
					IPEndPoint remoteEP = new IPEndPoint(IPAddress.Any, 0);
					byte[] bytes = _udp.Receive(ref remoteEP);
					string s = Encoding.UTF8.GetString(bytes);
					Dictionary<string, object> dictionary = MiniJson.Parse(s) as Dictionary<string, object>;
					if (dictionary == null)
					{
						continue;
					}
					object value;
					string text = (dictionary.TryGetValue("app", out value) ? (value as string) : null);
					if (text != "landisk")
					{
						continue;
					}
					string text2=remoteEP.Address.ToString();
                    if (NetworkInterface.GetAllNetworkInterfaces().Any(n=>n.OperationalStatus==OperationalStatus.Up&&n.GetIPProperties().UnicastAddresses.Any(a=>a.Address.Equals(remoteEP.Address))) || !Lan.Private(remoteEP.Address) || !Lan.OnLink(text2))
					{
						continue;
					}
					PeerItem peerItem = new PeerItem();
					peerItem.Name = (dictionary.TryGetValue("name", out value) ? (value as string) : text2);
					peerItem.Ip = text2;
					peerItem.Port = (dictionary.TryGetValue("port", out value) ? Convert.ToInt32(value) : 8422);
					peerItem.Share = (dictionary.TryGetValue("share", out value) ? (value as string) : "");
					bool announcedRunning = true;
					bool runningKnown=dictionary.TryGetValue("running", out value) && value is bool;
					if(runningKnown)announcedRunning=(bool)value;
					peerItem.RunningKnown276=runningKnown;
					peerItem.ServiceRunning=announcedRunning;
					peerItem.Sharing=runningKnown&&announcedRunning&&!string.IsNullOrWhiteSpace(peerItem.Share);
					if(!peerItem.Sharing)peerItem.Share="";
					peerItem.StateAt=DateTime.Now;
					if(!announcedRunning)peerItem.Share="";
					if(peerItem.Port<1||peerItem.Port>65535)continue;
                    peerItem.LegacyMac=!dictionary.ContainsKey("protocol")&&dictionary.TryGetValue("os",out value)&&Regex.IsMatch(Convert.ToString(value)??"","^(darwin|mac|macos|mac os x|osx)$",RegexOptions.IgnoreCase);
                    peerItem.Plain276=dictionary.TryGetValue("protocol",out value)?(value as string)=="http":peerItem.LegacyMac;
                    peerItem.Online = false;
					peerItem.Manual = false;
					lock (_map)
					{
						PeerItem prev;
                        if(!_map.TryGetValue(text2,out prev)||prev.Port!=peerItem.Port||prev.Share!=peerItem.Share||prev.ServiceRunning!=peerItem.ServiceRunning||prev.Plain276!=peerItem.Plain276){
                            lock(_states)_states.Remove(text2+":"+peerItem.Port);
                            _probeWake.Set();
                        }
                        _map[text2] = peerItem;
						_seen[text2] = DateTime.Now;
					}
					try
					{
						DateTime value2;
						if ((!_replied.TryGetValue(text2, out value2) || (DateTime.Now - value2).TotalSeconds > 3.0) && _udp != null)
						{
							_replied[text2] = DateTime.Now;
							byte[] array = BuildAnnounce();
							_udp.Send(array, array.Length, new IPEndPoint(IPAddress.Parse(text2), UdpPort));
						}
					}
					catch
					{
					}
				}
				catch
				{
					Thread.Sleep(500);
				}
			}
		}

		public List<PeerItem> Snapshot(Config cfg)
		{
			List<PeerItem> list = new List<PeerItem>();
			lock (_map)
			{
				foreach (KeyValuePair<string, PeerItem> item in _map)
				{
					item.Value.Announced=(DateTime.Now-_seen[item.Key]).TotalSeconds<=26;
                    list.Add(item.Value.CopyR3());
				}
			}
			var remembered=cfg.Manual.ToList();
            if(!string.IsNullOrEmpty(cfg.LastIp)&&!list.Any(p=>p.Ip==cfg.LastIp)&&!remembered.Contains(cfg.LastIp+":"+cfg.LastPort))remembered.Add(cfg.LastIp+":"+cfg.LastPort);
            foreach (string item2 in remembered)
            {
				string ip = item2;
				int port = 8422;
				int num = item2.LastIndexOf(':');
				if (num > 0)
				{
					ip = item2.Substring(0, num);
					int.TryParse(item2.Substring(num + 1), out port);
				}
				PeerItem peerItem = list.FirstOrDefault((PeerItem x) => x.Ip == ip && x.Port == port);
				if (peerItem != null)
				{
					peerItem.Manual = true;
					continue;
				}
				PeerItem peerItem2 = new PeerItem();
				peerItem2.Name = ip;
				peerItem2.Ip = ip;
				peerItem2.Port = port;
				peerItem2.Share = "";
				peerItem2.Manual = true;
				peerItem2.Online = false;
				list.Add(peerItem2);
			}
			foreach (PeerItem item3 in list)
            {
                bool ok;
                lock(_probe)item3.CheckedPort=_probe.TryGetValue(item3.Ip+":"+item3.Port,out ok);
                item3.Online=ok;
                PeerState276 remoteState=null;
                lock(_states)
                {
                    PeerState276 cached;
                    if(_states.TryGetValue(item3.Ip+":"+item3.Port,out cached))remoteState=cached;
                }
                if(ok&&remoteState!=null&&(DateTime.Now-remoteState.At).TotalSeconds<=6)
                {
                    item3.ServiceRunning=remoteState.Running;
                    item3.Sharing=remoteState.Sharing;
                    item3.Share=remoteState.Share??"";
                    item3.StateAt=remoteState.At;
                }
                else
                {
                    // 旧版本广播不带 running；在主动 /api/state 确认前，不把“已配置目录”当成“已开启共享”。
                    item3.ServiceRunning=false;
                    item3.Sharing=false;
                    item3.Share="";
                }
            }
            return (from x in list
				orderby x.Online descending, x.Manual descending
				select x).ToList();
		}

		public void Dispose()
		{
			_alive = false;
			try
			{
				if (_udp != null)
				{
					_udp.Close();
				}
			}
			catch
			{
			}
		}
	}
	internal class Req
	{
		public string Method = "GET";

		public string RawPath = "/";

		public string Path = "/";

		public string Version = "HTTP/1.1";

		public bool KeepAlive = true;

		public Dictionary<string, string> Headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

		public Stream BodyStream;

		public byte[] BodyData;

		public long BodyLen;

		public Stream S;

		public string RemoteIp = "";

		public string LocalIp = "";

		public string Header(string k, string d)
		{
			string value;
			if (!Headers.TryGetValue(k, out value))
			{
				return d;
			}
			return value;
		}
	}
	internal class Resp
	{
		public int Code = 200;

		public string Status = "OK";

		public List<KeyValuePair<string, string>> Headers = new List<KeyValuePair<string, string>>();

		public byte[] Body = new byte[0];

		public Stream Stream;

		public long StreamOffset;

		public long StreamCount = -1L;
	}
	internal class HttpCtx
	{
		public Req Req;

		public Resp Resp = new Resp();

		public Config Cfg;

		public MainForm Ui;

		public string LocalPortStr = "8422";

		public string DomainAuthority = "";

		public TcpClient Connection;

		public string Visit;

		public Action EndVisit;
	}
	internal class HttpServer
	{
		private sealed class RequestBody : Stream
		{
			private readonly Stream input;

			private readonly long length;

			private long remaining;

			public override bool CanRead
			{
				get
				{
					return true;
				}
			}

			public override bool CanSeek
			{
				get
				{
					return false;
				}
			}

			public override bool CanWrite
			{
				get
				{
					return false;
				}
			}

			public override long Length
			{
				get
				{
					return length;
				}
			}

			public override long Position
			{
				get
				{
					return length - remaining;
				}
				set
				{
					throw new NotSupportedException();
				}
			}

			public RequestBody(Stream source, long count)
			{
				input = source;
				length = (remaining = count);
			}

			public override int Read(byte[] buffer, int offset, int count)
			{
				if (remaining == 0 || count == 0)
				{
					return 0;
				}
				int num = input.Read(buffer, offset, (int)Math.Min(count, remaining));
				if (num <= 0)
				{
					throw new EndOfStreamException("请求体未完整送达");
				}
				remaining -= num;
				return num;
			}

			public override void Flush()
			{
			}

			public override long Seek(long o, SeekOrigin whence)
			{
				throw new NotSupportedException();
			}

			public override void SetLength(long n)
			{
				throw new NotSupportedException();
			}

			public override void Write(byte[] b, int o, int n)
			{
				throw new NotSupportedException();
			}
		}

		private class ChunkedStream : Stream
		{
			private Stream _s;

			private readonly byte[] hdr = new byte[1024];

			private int left;

			private bool _done;

			private long _pos;

			public override bool CanRead
			{
				get
				{
					return true;
				}
			}

			public override bool CanSeek
			{
				get
				{
					return false;
				}
			}

			public override bool CanWrite
			{
				get
				{
					return false;
				}
			}

			public override long Length
			{
				get
				{
					throw new NotSupportedException();
				}
			}

			public override long Position
			{
				get
				{
					return _pos;
				}
				set
				{
					throw new NotSupportedException();
				}
			}

			public ChunkedStream(Stream s)
			{
				_s = s;
			}

			private static int ReadHdrLine(Stream s, byte[] tmp)
			{
				int num = 0;
				while (true)
				{
					int num2 = s.ReadByte();
					if (num2 < 0)
					{
						break;
					}
					switch (num2)
					{
					case 13:
						continue;
					case 10:
						return num;
					}
					if (num < tmp.Length)
					{
						tmp[num++] = (byte)num2;
						continue;
					}
					return -1;
				}
				return -1;
			}

			private void Fill()
			{
				if (left > 0 || _done)
				{
					return;
				}
				int num = ReadHdrLine(_s, hdr);
				if (num <= 0)
				{
					throw new EndOfStreamException();
				}
				string text = Encoding.ASCII.GetString(hdr, 0, num);
				int num2 = text.IndexOf(';');
				if (num2 >= 0)
				{
					text = text.Substring(0, num2);
				}
				text = text.Trim();
				int result;
				if (!int.TryParse(text, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out result) || result < 0)
				{
					throw new InvalidDataException();
				}
				if (result == 0)
				{
					_done = true;
					int num3;
					do
					{
						num3 = ReadHdrLine(_s, hdr);
					}
					while (num3 > 0);
					if (num3 < 0)
					{
						throw new EndOfStreamException();
					}
				}
				else
				{
					left = result;
				}
			}

			public override void Flush()
			{
			}

			public override int Read(byte[] buffer, int offset, int count)
			{
				if (count <= 0)
				{
					return 0;
				}
				Fill();
				if (_done)
				{
					return 0;
				}
				int num = _s.Read(buffer, offset, Math.Min(count, left));
				if (num <= 0)
				{
					throw new EndOfStreamException();
				}
				left -= num;
				_pos += num;
				if (left == 0 && ReadHdrLine(_s, hdr) != 0)
				{
					throw new InvalidDataException();
				}
				return num;
			}

			public override long Seek(long offset, SeekOrigin origin)
			{
				throw new NotSupportedException();
			}

			public override void SetLength(long value)
			{
				throw new NotSupportedException();
			}

			public override void Write(byte[] buffer, int offset, int count)
			{
				throw new NotSupportedException();
			}
		}

		private TcpListener _listener;

		private Thread _accept;

		public int Port = 8422;

		public string Domain = "";

		public volatile bool Tls;
        public volatile bool PlainLan276;

		public volatile X509Certificate2 Cert;

		public Config Cfg;

		public MainForm Ui;

		public volatile bool Running = true;

		public bool IsListening30 { get { return _listener!=null; } }

		private static readonly object _logLock = new object();

		public string Authority
		{
			get
			{
				if (!(Domain == ""))
				{
					return Domain + ((Port == 443) ? "" : (":" + Port));
				}
				return "";
			}
		}

		public bool Start(int preferPort)
		{
			for (int i = preferPort; i < preferPort + ((!(Domain == "")) ? 1 : 20); i++)
			{
				try
				{
					_listener = new TcpListener(IPAddress.Any, i);
					_listener.Start();
					Port = i;
				}
				catch
				{
					_listener = null;
					continue;
				}
				break;
			}
			if (_listener == null)
			{
				return false;
			}
			_accept = new Thread(AcceptLoop);
			_accept.IsBackground = true;
			_accept.Start();
			return true;
		}

		public void Stop()
		{
			Running = false;
			try
			{
				if (_listener != null)
				{
					_listener.Stop();
				}
			}
			catch
			{
			}
		}

		private void AcceptLoop()
		{
			while (Running)
			{
				TcpClient client;
				try
				{
					client = _listener.AcceptTcpClient();
				}
				catch
				{
					break;
				}
				Thread thread = new Thread((ThreadStart)delegate
				{
					Serve(client);
				});
				thread.IsBackground = true;
				thread.Start();
			}
		}

		private void Serve(TcpClient client)
		{
			try
			{
				client.ReceiveTimeout = 120000;
				client.SendTimeout = 120000;
				try
				{
					client.ReceiveBufferSize = 262144;
					client.SendBufferSize = 262144;
				}
				catch
				{
				}
				try
				{
					client.NoDelay = true;
				}
				catch
				{
				}
				Stream stream = client.GetStream();
                bool secure276=Tls,plain276=PlainLan276;
                if(plain276&&!Lan.OnLink(((IPEndPoint)client.Client.RemoteEndPoint).Address.ToString(),((IPEndPoint)client.Client.LocalEndPoint).Address))return;
				if (secure276)
				{
					IPAddress address = ((IPEndPoint)client.Client.LocalEndPoint).Address;
					if (Cert == null || !Lan.OnLink(((IPEndPoint)client.Client.RemoteEndPoint).Address.ToString(), address))
					{
						return;
					}
					client.Client.Ttl = 1;
					SslStream sslStream = new SslStream(stream, false);
					sslStream.AuthenticateAsServer(Cert, false, SslProtocols.Tls12, false);
					stream = sslStream;
				}
				Req req;
				do
				{
					req = ReadRequest(stream);
					if (req == null)
					{
						break;
					}
					req.RemoteIp = ((IPEndPoint)client.Client.RemoteEndPoint).Address.ToString();
					req.LocalIp = ((IPEndPoint)client.Client.LocalEndPoint).Address.ToString();
					if (!Running)
					{
						break;
					}
					if(secure276!=Tls||plain276!=PlainLan276)break;
                    if (Domain != "")
					{
						if (!req.Header("Host", "").Equals(Authority, StringComparison.OrdinalIgnoreCase))
						{
							break;
						}
					}
					else if ((secure276||plain276) && req.Header("Host", "") != req.LocalIp + ":" + Port && (!(req.LocalIp == "127.0.0.1") || !(req.Header("Host", "") == "localhost:" + Port)))
					{
						break;
					}
					Resp resp = new Resp();
					if (secure276||plain276)
					{
						resp.Headers.Add(new KeyValuePair<string, string>("Referrer-Policy", "no-referrer"));
						resp.Headers.Add(new KeyValuePair<string, string>("X-DNS-Prefetch-Control", "off"));
						resp.Headers.Add(new KeyValuePair<string, string>("Content-Security-Policy", "default-src 'self'; connect-src 'self'; script-src 'self' 'unsafe-inline'; style-src 'self' 'unsafe-inline'; img-src 'self' data: blob:; media-src 'self' blob:; font-src 'self' data:; frame-src 'self' blob:; frame-ancestors 'self'; base-uri 'none'; form-action 'self'"));
					}
					HttpCtx httpCtx = new HttpCtx();
					httpCtx.Req = req;
					httpCtx.Resp = resp;
					httpCtx.Cfg = Cfg;
					httpCtx.Ui = Ui;
					httpCtx.DomainAuthority = Authority;
					httpCtx.LocalPortStr = Port.ToString();
					httpCtx.Connection = client;
					try
					{
						Router.Handle(httpCtx);
					}
					catch (Exception ex)
					{
						resp = new Resp();
						resp.Code = 500;
						resp.Status = "Internal Server Error";
						resp.Body = Encoding.UTF8.GetBytes("server error: " + ex.Message);
						resp.Headers.Add(new KeyValuePair<string, string>("Content-Type", "text/plain; charset=utf-8"));
					}
					bool headOnly = req.Method == "HEAD";
					try
					{
						WriteResponse(stream, req, resp, headOnly);
					}
					finally
					{
						if (httpCtx.EndVisit != null)
						{
							httpCtx.EndVisit();
						}
					}
					LogReq(req.RemoteIp, req.Method, req.Path, resp.Code);
					if (!req.KeepAlive)
					{
						break;
					}
					try
					{
						Stream bodyStream = req.BodyStream;
						if (bodyStream == null || req.BodyLen == 0)
						{
							continue;
						}
						byte[] array = new byte[8192];
						if (req.BodyLen < 0)
						{
							while (bodyStream.Read(array, 0, array.Length) > 0)
							{
							}
							continue;
						}
						long num = req.BodyLen;
						while (num > 0)
						{
							int num2 = bodyStream.Read(array, 0, (int)Math.Min(array.Length, num));
							if (num2 > 0)
							{
								num -= num2;
								continue;
							}
							break;
						}
					}
					catch
					{
					}
				}
				while (req.KeepAlive);
			}
			catch
			{
			}
			finally
			{
				try
				{
					client.Close();
				}
				catch
				{
				}
			}
		}

		internal static void LogReq(string ip, string method, string path, int code)
		{
			try
			{
				lock (_logLock)
				{
					string userAppDataPath = Application.UserAppDataPath;
					userAppDataPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "LanDisk");
					if (!Directory.Exists(userAppDataPath))
					{
						Directory.CreateDirectory(userAppDataPath);
					}
					string contents = DateTime.Now.ToString("MM-dd HH:mm:ss") + " " + ip + " " + method + " " + path + " -> " + code + "\r\n";
					File.AppendAllText(Path.Combine(userAppDataPath, "req.log"), contents, Encoding.UTF8);
				}
			}
			catch
			{
			}
		}

		internal Req ReadRequest(Stream ns)
		{
			try
			{
				StringBuilder stringBuilder = new StringBuilder();
				int num = 0;
				while (num < 131072)
				{
					int num2 = ns.ReadByte();
					if (num2 < 0)
					{
						return null;
					}
					stringBuilder.Append((char)num2);
					num++;
					if (num >= 4 && stringBuilder.ToString(num - 4, 4) == "\r\n\r\n")
					{
						break;
					}
				}
				string text = stringBuilder.ToString();
				if (text.Length < 4)
				{
					return null;
				}
				string[] array = text.Replace("\r\n", "\n").Split('\n');
				string text2 = array[0];
				if (text2.Length == 0)
				{
					return null;
				}
				Req req = new Req();
				req.S = ns;
				string[] array2 = text2.Split(' ');
				if (array2.Length < 2)
				{
					return null;
				}
				req.Method = array2[0].ToUpperInvariant();
				req.RawPath = array2[1];
				req.Version = ((array2.Length >= 3) ? array2[2] : "HTTP/1.1");
				if (req.RawPath.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
				{
					int num3 = req.RawPath.IndexOf('/', 7);
					req.RawPath = ((num3 >= 0) ? req.RawPath.Substring(num3) : "/");
				}
				int num4 = req.RawPath.IndexOf('?');
				req.Path = ((num4 >= 0) ? req.RawPath.Substring(0, num4) : req.RawPath);
				for (int i = 1; i < array.Length; i++)
				{
					string text3 = array[i];
					int num5 = text3.IndexOf(':');
					if (num5 > 0)
					{
						req.Headers[text3.Substring(0, num5).Trim()] = text3.Substring(num5 + 1).Trim();
					}
				}
				string value;
				if (req.Version == "HTTP/1.0")
				{
					req.KeepAlive = req.Headers.TryGetValue("Connection", out value) && value.ToLowerInvariant().Contains("keep-alive");
				}
				else
				{
					req.KeepAlive = !req.Headers.TryGetValue("Connection", out value) || !value.ToLowerInvariant().Contains("close");
				}
				string value2;
				long result;
				if (req.Headers.TryGetValue("Content-Length", out value2) && long.TryParse(value2, out result) && result > 0)
				{
					req.BodyLen = result;
				}
				string value3;
				if (req.BodyLen <= 0 && req.Headers.TryGetValue("Transfer-Encoding", out value3) && value3.ToLowerInvariant().Contains("chunked"))
				{
					req.BodyLen = -1L;
				}
				string value4;
				if (req.BodyLen != 0 && req.Headers.TryGetValue("Expect", out value4) && value4.ToLowerInvariant().Contains("100-continue"))
				{
					byte[] bytes = Encoding.ASCII.GetBytes("HTTP/1.1 100 Continue\r\n\r\n");
					ns.Write(bytes, 0, bytes.Length);
					ns.Flush();
				}
				if (req.BodyLen == -1)
				{
					req.BodyStream = new ChunkedStream(ns);
				}
				else
				{
					req.BodyStream = new RequestBody(ns, req.BodyLen);
				}
				return req;
			}
			catch
			{
				return null;
			}
		}

		private static void WriteResponse(Stream ns, Req req, Resp r, bool headOnly)
		{
			StringBuilder stringBuilder = new StringBuilder();
			stringBuilder.Append("HTTP/1.1 ").Append(r.Code).Append(' ')
				.Append(r.Status)
				.Append("\r\n");
			stringBuilder.Append("Server: LanDisk/4.0\r\n");
			stringBuilder.Append("Date: ").Append(DateTime.UtcNow.ToString("r")).Append("\r\n");
			bool flag = false;
			foreach (KeyValuePair<string, string> header in r.Headers)
			{
				if (header.Key.Equals("Connection", StringComparison.OrdinalIgnoreCase))
				{
					flag = true;
				}
				stringBuilder.Append(header.Key).Append(": ").Append(header.Value)
					.Append("\r\n");
			}
			if (!flag)
			{
				stringBuilder.Append("Connection: ").Append(req.KeepAlive ? "keep-alive" : "close").Append("\r\n");
			}
			if (r.Stream == null)
			{
				stringBuilder.Append("Content-Length: ").Append(r.Body.Length).Append("\r\n");
			}
			else
			{
				stringBuilder.Append("Content-Length: ").Append((r.StreamCount < 0) ? 0 : r.StreamCount).Append("\r\n");
			}
			stringBuilder.Append("\r\n");
			byte[] bytes = Encoding.ASCII.GetBytes(stringBuilder.ToString());
			ns.Write(bytes, 0, bytes.Length);
			if (headOnly)
			{
				ns.Flush();
				try
				{
					if (r.Stream != null)
					{
						r.Stream.Close();
					}
					return;
				}
				catch
				{
					return;
				}
			}
			if (r.Stream != null)
			{
				try
				{
					if (r.StreamOffset > 0)
					{
						r.Stream.Seek(r.StreamOffset, SeekOrigin.Begin);
					}
					long num = r.StreamCount;
					byte[] buffer = new byte[65536];
					while (num != 0)
					{
						int count = (int)((num > 0) ? Math.Min(65536L, num) : 65536);
						int num2 = r.Stream.Read(buffer, 0, count);
						if (num2 > 0)
						{
							ns.Write(buffer, 0, num2);
							if (num > 0)
							{
								num -= num2;
							}
							continue;
						}
						break;
					}
				}
				finally
				{
					try
					{
						r.Stream.Close();
					}
					catch
					{
					}
				}
			}
			else if (r.Body.Length > 0)
			{
				ns.Write(r.Body, 0, r.Body.Length);
			}
			ns.Flush();
		}
	}
	internal static class Router
	{
		public static void Handle(HttpCtx ctx)
		{
			try
			{
				Dispatch(ctx);
			}
			catch (FileActions.Challenge challenge)
			{
				ctx.Resp.Code = 403;
				ctx.Resp.Status = "Forbidden";
				ctx.Resp.Headers.Add(new KeyValuePair<string, string>("Content-Type", "text/html; charset=utf-8"));
				if (ctx.Req.Header("Sec-Fetch-Dest", "") == "document" || ctx.Req.Header("Accept", "").Contains("text/html"))
				{
					using (StreamReader streamReader = new StreamReader(typeof(Router).Assembly.GetManifestResourceStream("unlock.html"), Encoding.UTF8))
					{
						string text = streamReader.ReadToEnd().Replace("__STEP__", string.IsNullOrEmpty(ctx.Visit) ? Guid.NewGuid().ToString("N") : ctx.Visit).Replace("__CHALLENGE__", challenge.Json().Replace("<", "\\u003c").Replace(">", "\\u003e"));
						ctx.Resp.Body = Encoding.UTF8.GetBytes(Pages.ShareRootPage(ctx).Replace("</head>", text + "</head>"));
						return;
					}
				}
				ctx.Resp.Body = Encoding.UTF8.GetBytes("Access denied");
			}
		}

		private static bool BrowserDocument(HttpCtx ctx)
		{
			string method = ctx.Req.Method;
			if (method != "GET" && method != "HEAD") return false;
			return ctx.Req.Header("Sec-Fetch-Dest", "") == "document" || ctx.Req.Header("Accept", "").Contains("text/html");
		}

		private static byte[] ReadJsonBody(HttpCtx ctx)
		{
			if (ctx.Req.BodyData != null) return ctx.Req.BodyData;
			if (ctx.Req.BodyLen <= 0 || ctx.Req.BodyStream == null)
			{
				ctx.Req.BodyData = new byte[0];
				return ctx.Req.BodyData;
			}
			byte[] data = new byte[ctx.Req.BodyLen];
			long remaining = ctx.Req.BodyLen;
			int offset = 0;
			while (remaining > 0)
			{
				int n = ctx.Req.BodyStream.Read(data, offset, (int)Math.Min(remaining, data.Length - offset));
				if (n <= 0) break;
				offset += n;
				remaining -= n;
			}
			ctx.Req.BodyData = data;
			return data;
		}

		private static string BodyOp(HttpCtx ctx)
		{
			try
			{
				Dictionary<string, object> body = MiniJson.Parse(Encoding.UTF8.GetString(ReadJsonBody(ctx))) as Dictionary<string, object>;
				object value;
				if (body != null && body.TryGetValue("op", out value)) return Convert.ToString(value) ?? "";
			}
			catch { }
			return "";
		}

		private static bool AuthFreeApi(HttpCtx ctx, string op)
		{
			if (ctx.Req.Method != "POST" || ctx.Req.Path != "/api/items") return false;
			return op == "verify" || op == "logout" || op == "session";
		}

		private static void RenderChallengePage(HttpCtx ctx, FileActions.Challenge challenge)
		{
			using (StreamReader streamReader = new StreamReader(typeof(Router).Assembly.GetManifestResourceStream("unlock.html"), Encoding.UTF8))
			{
				string text = streamReader.ReadToEnd().Replace("__STEP__", string.IsNullOrEmpty(ctx.Visit) ? Guid.NewGuid().ToString("N") : ctx.Visit).Replace("__CHALLENGE__", challenge.Json().Replace("<", "\\u003c").Replace(">", "\\u003e"));
				ctx.Resp.Code = 403;
				ctx.Resp.Status = "Forbidden";
				ctx.Resp.Headers.Add(new KeyValuePair<string, string>("Content-Type", "text/html; charset=utf-8"));
				ctx.Resp.Body = Encoding.UTF8.GetBytes(Pages.ShareRootPage(ctx).Replace("</head>", text + "</head>"));
			}
		}

		private static void Dispatch(HttpCtx ctx)
		{
			string path = ctx.Req.Path;
			VisitorGate visitors = ctx.Cfg.Visitors;
			if (!visitors.Allowed(ctx))
			{
				return;
			}
			bool flag = Dav.IsEndpoint(path) || Dav.RootAlias(ctx.Cfg, path) != null;
			if (!flag && (path == "/" || path == "") && (ctx.Req.Method == "PROPFIND" || ctx.Req.Method == "OPTIONS"))
			{
				flag = true;
			}
			string bodyOp = "";
			bool binaryPart = ctx.Req.Header("X-QS-Part", "") != "" || ctx.Req.Header("Content-Type", "").IndexOf("octet-stream", StringComparison.OrdinalIgnoreCase) >= 0;
			if (!flag && path == "/api/items" && ctx.Req.Method == "POST" && !binaryPart) bodyOp = BodyOp(ctx);
			bool authFree = AuthFreeApi(ctx, bodyOp);
			if (!flag && path != "/api/state" && !authFree && !Pages.AuthOk(ctx))
			{
				FileActions.Challenge globalChallenge = new FileActions.Challenge("password", "global", "共享访问密码");
				if (BrowserDocument(ctx))
				{
					RenderChallengePage(ctx, globalChallenge);
					return;
				}
				bool isApi = path.StartsWith("/api/");
				ctx.Resp.Code = 401;
				ctx.Resp.Status = "Unauthorized";
				if (isApi)
				{
					ctx.Resp.Headers.Add(new KeyValuePair<string, string>("Content-Type", "application/json; charset=utf-8"));
					ctx.Resp.Body = Encoding.UTF8.GetBytes(globalChallenge.Json());
				}
				else
				{
					ctx.Resp.Headers.Add(new KeyValuePair<string, string>("WWW-Authenticate", "Basic realm=\"LanDisk\""));
					ctx.Resp.Body = Encoding.UTF8.GetBytes("<meta charset='utf-8'>需要密码访问");
				}
				return;
			}
			if(path=="/media274.js"){
                ctx.Resp.Headers.Add(new KeyValuePair<string,string>("Content-Type","application/javascript; charset=utf-8"));
                using(var input=typeof(Router).Assembly.GetManifestResourceStream("mp4box.js"))
                using(var data=new MemoryStream()){ input.CopyTo(data);ctx.Resp.Body=data.ToArray(); }
                return;
            }
            bool flag2 = VisitorGate.Admin(ctx);
			if (path == "/" && !flag && !flag2)
			{
				ctx.Resp.Code = 302;
				ctx.Resp.Status = "Found";
				ctx.Resp.Headers.Add(new KeyValuePair<string, string>("Location", "/files/"));
				return;
			}
			if (path == "/api/state" && !flag2)
			{
				Config cfg = ctx.Cfg;
				string s = "{\"shareAuthority\":" + MiniJson.Q((ctx.Ui == null) ? "" : ctx.Ui.DomainLink()) + ",\"name\":" + MiniJson.Q(cfg.Name) + ",\"ip\":" + MiniJson.Q(ctx.Req.LocalIp) + ",\"port\":" + ctx.LocalPortStr + ",\"os\":\"windows\",\"running\":" + (cfg.Running ? "true" : "false") + ",\"hasPassword\":" + ((cfg.Password == "") ? "false" : "true") + ",\"shareName\":" + MiniJson.Q((cfg.Running && cfg.FirstFolder() != "") ? Path.GetFileName(cfg.FirstFolder().TrimEnd('\\')) : "") + "}";
				ctx.Resp.Headers.Add(new KeyValuePair<string, string>("Content-Type", "application/json; charset=utf-8"));
				ctx.Resp.Body = Encoding.UTF8.GetBytes(s);
				return;
			}
			if (path.StartsWith("/api/") && path != "/api/state" && path != "/api/icon9.png" && path != "/api/selection.zip" && path != "/api/items" && path != "/api/visitors" && path != "/api/upload" && path != "/api/mkdir" && path != "/api/delete" && (!flag2 || ctx.Req.Method != "POST"))
			{
				visitors.Reject(ctx, 403, "仅共享主机可管理服务");
				return;
			}
			if (path == "/api/appearance" && (ctx.Req.BodyLen < 1 || ctx.Req.BodyLen > 13000000 || ctx.Req.Header("X-QuickShare", "") != "1"))
			{
				visitors.Reject(ctx, 403, "背景无效");
				return;
			}
			if (path == "/api/visitors" && (ctx.Req.BodyLen < 0 || ctx.Req.BodyLen > (ctx.Req.Header("X-QS-Chat","")!="" && ctx.Req.Header("X-QuickShare","")=="1" ? 10485760 : 8192)))
			{
				visitors.Reject(ctx, 403, "请求无效");
				return;
			}
			if (path == "/api/visitors" && ctx.Req.Header("X-QS-Remote-Key", "") != "")
			{
				RemoteWeb30.ForwardVisitors29(ctx);
				return;
			}
			if (!path.StartsWith("/t/") && !flag && !path.StartsWith("/files"))
			{
				switch (path)
				{
				case "/api/items":
				case "/api/visitors":
				case "/api/upload":
				case "/api/mkdir":
				case "/api/delete":
					goto IL_049e;
				}
				if (!(path == "/api/selection.zip"))
				{
					goto IL_04f2;
				}
			}
			goto IL_049e;
			IL_04f2:
			if (flag2)
			{
				ctx.Resp.Headers.Add(new KeyValuePair<string, string>("X-Frame-Options", "SAMEORIGIN"));
			}
			if (path.StartsWith("/files/") || path == "/")
			{
				ctx.Resp.Headers.Add(new KeyValuePair<string, string>("Accept-CH", "Sec-CH-UA-Model"));
			}
			if (path == "/" && !flag)
			{
				ctx.Resp.Body = Encoding.UTF8.GetBytes(Pages.MainUI(ctx));
				ctx.Resp.Headers.Add(new KeyValuePair<string, string>("Content-Type", "text/html; charset=utf-8"));
				ctx.Resp.Headers.Add(new KeyValuePair<string, string>("Cache-Control", "no-store"));
				return;
			}
			if (path == "/api/icon9.png" && ctx.Req.Method == "GET")
			{
				byte[] png = Branding.Png;
				if (png == null)
				{
					ctx.Resp.Code = 404;
					ctx.Resp.Status = "Not Found";
				}
				else
				{
					ctx.Resp.Headers.Add(new KeyValuePair<string, string>("Content-Type", "image/png"));
					ctx.Resp.Headers.Add(new KeyValuePair<string, string>("Cache-Control", "private, no-cache"));
					ctx.Resp.Body = png;
				}
				return;
			}
			if (path == "/xundrop-windows-3.0.2-pro.exe" && ctx.Req.Method == "GET")
			{
				if (!visitors.Enter(ctx)) return;
				Stream package = typeof(Router).Assembly.GetManifestResourceStream("XunDrop-Windows-3.0.2-Pro.exe");
				if (package == null)
				{
					ctx.Resp.Code = 404;
					ctx.Resp.Status = "Not Found";
					ctx.Resp.Body = Encoding.UTF8.GetBytes("Windows package unavailable");
					return;
				}
				string name = "熙俊快传-XunDrop-Windows-3.0.2-Pro.exe";
				ctx.Resp.Headers.Add(new KeyValuePair<string, string>("Content-Type", "application/octet-stream"));
				ctx.Resp.Headers.Add(new KeyValuePair<string, string>("Content-Disposition",
					"attachment; filename=\"XunDrop-Windows-3.0.2-Pro.exe\"; filename*=UTF-8''" + Uri.EscapeDataString(name)));
				ctx.Resp.Headers.Add(new KeyValuePair<string, string>("Cache-Control", "private, no-store"));
				ctx.Resp.Stream = package;
				ctx.Resp.StreamCount = package.Length;
				return;
			}
			if (path == "/xundrop-receiver.exe" && ctx.Req.Method == "GET")
			{
				if (!visitors.Enter(ctx))
				{
					return;
				}
				try
				{
					string receiverPath = System.Diagnostics.Process.GetCurrentProcess().MainModule.FileName;
					FileStream receiverStream = new FileStream(receiverPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
					ctx.Resp.Code = 200;
					ctx.Resp.Status = "OK";
					ctx.Resp.Headers.Add(new KeyValuePair<string, string>("Content-Type", "application/octet-stream"));
					ctx.Resp.Headers.Add(new KeyValuePair<string, string>("Content-Disposition", "attachment; filename=\"XunDrop-3.0.2-Pro.exe\""));
					ctx.Resp.Headers.Add(new KeyValuePair<string, string>("Cache-Control", "private, no-store"));
					ctx.Resp.Stream = receiverStream;
					ctx.Resp.StreamCount = receiverStream.Length;
				}
				catch
				{
					ctx.Resp.Code = 404;
					ctx.Resp.Status = "Not Found";
					ctx.Resp.Body = Encoding.UTF8.GetBytes("receiver unavailable");
				}
				return;
			}
			if (path == "/api/selection.zip" && ctx.Req.Method == "GET")
			{
				try
				{
					if (!ctx.Cfg.Running || !ctx.Req.RawPath.StartsWith("/api/selection.zip?items=") || ctx.Req.RawPath.Length > 8000)
					{
						throw new IOException();
					}
					List<object> paths = MiniJson.Parse(Uri.UnescapeDataString(ctx.Req.RawPath.Substring("/api/selection.zip?items=".Length))) as List<object>;
					FileActions.Archive(ctx, paths);
					return;
				}
				catch (FileActions.Challenge)
				{
					throw;
				}
				catch
				{
					ctx.Resp.Code = 400;
					ctx.Resp.Status = "Bad Request";
					return;
				}
			}
			if (path.StartsWith("/t/"))
			{
				FileActions.Redeem(ctx);
			}
			else if (path.StartsWith("/api/"))
			{
				Api.Handle(ctx);
			}
			else if (path == "/files")
			{
				ctx.Resp.Code = 301;
				ctx.Resp.Status = "Moved Permanently";
				ctx.Resp.Headers.Add(new KeyValuePair<string, string>("Location", "/files/"));
			}
			else if (RemoteWeb30.Matches(path))
			{
				RemoteWeb30.Handle(ctx);
			}
			else if (path.StartsWith("/files"))
			{
				Pages.ServeFiles(ctx);
			}
			else if (flag)
			{
				Dav.Handle(ctx);
			}
			else
			{
				ctx.Resp.Code = 404;
				ctx.Resp.Status = "Not Found";
				ctx.Resp.Body = Encoding.UTF8.GetBytes("404");
			}
			return;
			IL_049e:
			ctx.Resp.Headers.Add(new KeyValuePair<string, string>("Cache-Control", "private, no-store"));
			// UI23：共享停止后，普通访客仍得到 503；本机管理窗口必须继续进入路由，
			// 否则 /files 页面和 /api/items 状态接口会在最外层被统一拦成纯文本。
			if (!ctx.Cfg.Running && !flag2)
			{
				visitors.Reject(ctx, 503, "共享已关闭");
				return;
			}
			if ((!flag || Pages.AuthOk(ctx)) && !visitors.Enter(ctx))
			{
				return;
			}
			goto IL_04f2;
		}
	}
	internal static class RemoteWeb30
	{
		private const string Marker="/files/r30w-";
			private static readonly object authLock34=new object();
			private static readonly Dictionary<string,string> passwords34=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
			private static string OriginKey34(Uri origin){return origin.GetLeftPart(UriPartial.Authority).TrimEnd('/');}
        internal static RemoteCertificateValidationCallback PeerCertificate28(Uri origin){
            // Scope the desktop LAN certificate exception to the selected peer.
            return delegate(object sender,X509Certificate cert,X509Chain chain,SslPolicyErrors errors){
                var request=sender as HttpWebRequest;
                return errors==SslPolicyErrors.None || (cert!=null && chain!=null && chain.ChainElements.Count>0 && request!=null && Lan.OnLink(origin.Host) &&
                    request.Address.GetLeftPart(UriPartial.Authority)==origin.GetLeftPart(UriPartial.Authority) &&
                    (errors & ~SslPolicyErrors.RemoteCertificateChainErrors)==0 &&
                    DateTime.UtcNow>=chain.ChainElements[0].Certificate.NotBefore.ToUniversalTime() &&
                    DateTime.UtcNow<=chain.ChainElements[0].Certificate.NotAfter.ToUniversalTime());
            };
        }
			internal static Uri OriginFromToken34(string token){
				if(String.IsNullOrWhiteSpace(token))throw new IOException("远程设备标识无效");
				string text=token.Trim();
				if(text.StartsWith(Marker,StringComparison.OrdinalIgnoreCase))text=text.Substring(Marker.Length);
				else if(text.StartsWith("r30w-",StringComparison.OrdinalIgnoreCase))text=text.Substring(5);
				int slash=text.IndexOf('/');
				if(slash>=0)text=text.Substring(0,slash);
				Uri parsed=new Uri(DecodeToken(text),UriKind.Absolute);
				if(!Lan.OnLink(parsed.Host)||IPAddress.IsLoopback(IPAddress.Parse(parsed.Host))||parsed.UserInfo!=""||parsed.AbsolutePath!="/"||parsed.Query!=""||parsed.Fragment!=""||parsed.Scheme!="http"&&parsed.Scheme!="https")throw new IOException("远程协议无效");
				return parsed;
			}
			internal static void SetPassword34(Uri origin,string password){
				lock(authLock34)passwords34[OriginKey34(origin)]=password??"";
			}
			internal static void ClearPassword34(Uri origin){
				lock(authLock34)passwords34.Remove(OriginKey34(origin));
			}
			internal static string PasswordFor34(Uri origin){
				if(origin==null)return "";
				string password=null;
				lock(authLock34)passwords34.TryGetValue(OriginKey34(origin),out password);
				return password??"";
			}
			private static string AuthorizationHeader34(Uri origin){
				string password=PasswordFor34(origin);
				if(String.IsNullOrEmpty(password))return null;
				return "Basic "+Convert.ToBase64String(Encoding.UTF8.GetBytes(":"+password));
			}
			internal static void VerifyPassword34(Uri origin,string password){
				SetPassword34(origin,password);
				try{
					HttpWebRequest request=(HttpWebRequest)WebRequest.Create(new Uri(origin,"files/"));
					request.Method="GET";
					request.Timeout=6000;
					request.ReadWriteTimeout=6000;
					request.AllowAutoRedirect=false;
					request.Headers[HttpRequestHeader.Authorization]="Basic "+Convert.ToBase64String(Encoding.UTF8.GetBytes(":"+(password??"")));
                request.ServerCertificateValidationCallback=PeerCertificate28(origin);
					using(HttpWebResponse response=(HttpWebResponse)request.GetResponse()){}
				}catch(WebException ex){
					HttpWebResponse response=ex.Response as HttpWebResponse;
					if(response!=null){
						using(response){
							if(response.StatusCode==HttpStatusCode.Unauthorized){
								ClearPassword34(origin);
								throw new IOException("密码不正确，或对方已经更改访问密码");
							}
						}
						return;
					}
					ClearPassword34(origin);
					throw new IOException("暂时无法连接对方设备，请确认设备在线后重试");
				}catch{
					ClearPassword34(origin);
					throw;
				}
			}
		public static bool Matches(string path){
			return !String.IsNullOrEmpty(path)&&path.StartsWith(Marker,StringComparison.OrdinalIgnoreCase);
		}
		internal static string DecodeToken(string token){
			token=token.Replace('-','+').Replace('_','/');
			switch(token.Length%4){case 2:token+="==";break;case 3:token+="=";break;}
			return Encoding.UTF8.GetString(Convert.FromBase64String(token));
		}
		private static byte[] ReadAll(Stream input){
			using(var ms=new MemoryStream()){
				byte[] buffer=new byte[65536];int n;
				while((n=input.Read(buffer,0,buffer.Length))>0)ms.Write(buffer,0,n);
				return ms.ToArray();
			}
		}
		public static void Handle(HttpCtx ctx){
			Uri authOrigin34=null;
			try{
				if(!VisitorGate.Admin(ctx)){
					ctx.Resp.Code=403;
					ctx.Resp.Headers.Add(new KeyValuePair<string,string>("Content-Type","text/plain; charset=utf-8"));
					ctx.Resp.Body=Encoding.UTF8.GetBytes("仅本机桌面端可以使用远程浏览代理");
					return;
				}
				string raw=ctx.Req.RawPath;
				if(String.IsNullOrEmpty(raw))raw=ctx.Req.Path;
				int q=raw.IndexOf('?');
				string pathOnly=q<0?raw:raw.Substring(0,q);
				string query=q<0?"":raw.Substring(q);
				if(!pathOnly.StartsWith("/files/",StringComparison.OrdinalIgnoreCase))throw new IOException("远程地址无效");
				string rest=pathOnly.Substring(7);
				int slash=rest.IndexOf('/');
				string key=slash<0?rest:rest.Substring(0,slash);
				if(!key.StartsWith("r30w-",StringComparison.Ordinal))throw new IOException("远程标识无效");
				Uri origin;
				try{origin=OriginFromToken34(key);authOrigin34=origin;}
				catch(IOException){throw;}
				catch{throw new IOException("远程设备地址无效");}
				string suffix=slash<0?"":rest.Substring(slash+1);
				if(String.IsNullOrEmpty(suffix))suffix="files/";
				Uri url=new Uri(origin,suffix+query);
                if(url.GetLeftPart(UriPartial.Authority)!=origin.GetLeftPart(UriPartial.Authority))throw new IOException("共享地址无效");

				HttpWebRequest req=(HttpWebRequest)WebRequest.Create(url);
                req.ServerCertificateValidationCallback=RemoteWeb30.PeerCertificate28(origin);
				req.Method="GET";
				req.Timeout=20000;
				req.ReadWriteTimeout=60000;
				req.AutomaticDecompression=DecompressionMethods.GZip|DecompressionMethods.Deflate;
				req.AllowAutoRedirect=true;
				req.UserAgent="XunDrop-V3-RemoteBrowser/3.0 (Windows NT 10.0; Win64; x64)";
				string remoteAuthorization34=AuthorizationHeader34(origin);
				if(!String.IsNullOrEmpty(remoteAuthorization34))req.Headers[HttpRequestHeader.Authorization]=remoteAuthorization34;
				string remoteRange34=ctx.Req.Header("Range","");
				if(!String.IsNullOrWhiteSpace(remoteRange34))req.Headers.Add("Range",remoteRange34);
				using(HttpWebResponse rs=(HttpWebResponse)req.GetResponse()){
					byte[] bytes=ReadAll(rs.GetResponseStream());
					string contentType=rs.ContentType??"application/octet-stream";
					if(contentType.IndexOf("html",StringComparison.OrdinalIgnoreCase)>=0){
						string html=Encoding.UTF8.GetString(bytes);
						string localFiles="/files/"+key+"/files/";
						html=html.Replace("\"/files/","\""+localFiles).Replace("'/files/","'"+localFiles);
						bytes=Encoding.UTF8.GetBytes(html);
						contentType="text/html; charset=utf-8";
					}
					ctx.Resp.Code=(int)rs.StatusCode;
					ctx.Resp.Status=rs.StatusDescription;
					ctx.Resp.Headers.Add(new KeyValuePair<string,string>("Content-Type",contentType));
					string disposition=rs.Headers["Content-Disposition"];
					if(!String.IsNullOrEmpty(disposition))ctx.Resp.Headers.Add(new KeyValuePair<string,string>("Content-Disposition",disposition));
						CopyRemoteHeader34(rs,ctx,"Content-Range");
						CopyRemoteHeader34(rs,ctx,"Accept-Ranges");
						CopyRemoteHeader34(rs,ctx,"ETag");
						CopyRemoteHeader34(rs,ctx,"Last-Modified");
					ctx.Resp.Headers.Add(new KeyValuePair<string,string>("Cache-Control","no-store"));
					ctx.Resp.Body=bytes;
				}
			}catch(WebException we){
				HttpWebResponse er=we.Response as HttpWebResponse;
				if(er!=null){
					using(er){
						ctx.Resp.Code=(int)er.StatusCode;
						ctx.Resp.Status=er.StatusDescription;
						if(er.StatusCode==HttpStatusCode.Unauthorized&&authOrigin34!=null){
							ClearPassword34(authOrigin34);
							ctx.Resp.Headers.Add(new KeyValuePair<string,string>("Cache-Control","no-store"));
							ctx.Resp.Headers.Add(new KeyValuePair<string,string>("X-QS-Remote-Auth","required"));
							bool remoteFetch34=ctx.Req.Header("X-QS-Remote-Fetch","")=="1";
							if(!remoteFetch34){
								ctx.Resp.Code=200;
								ctx.Resp.Status="OK";
								ctx.Resp.Headers.Add(new KeyValuePair<string,string>("Content-Type","text/html; charset=utf-8"));
								ctx.Resp.Body=Encoding.UTF8.GetBytes(Pages.ShareRootPage(ctx));
								return;
							}
							ctx.Resp.Headers.Add(new KeyValuePair<string,string>("Content-Type","application/json; charset=utf-8"));
							ctx.Resp.Body=Encoding.UTF8.GetBytes("{\"ok\":false,\"needRemoteAuth34\":true,\"error\":\"需要输入对方共享密码\"}");
							return;
						}
						byte[] bytes=ReadAll(er.GetResponseStream());
						ctx.Resp.Headers.Add(new KeyValuePair<string,string>("Content-Type",er.ContentType??"text/plain; charset=utf-8"));
						ctx.Resp.Body=bytes;
					}
				}else{
					ctx.Resp.Code=502;
					ctx.Resp.Status="Bad Gateway";
					ctx.Resp.Headers.Add(new KeyValuePair<string,string>("Content-Type","text/plain; charset=utf-8"));
					ctx.Resp.Body=Encoding.UTF8.GetBytes("无法连接对方共享："+we.Message);
				}
			}catch(Exception e){
				ctx.Resp.Code=502;
				ctx.Resp.Status="Bad Gateway";
				ctx.Resp.Headers.Add(new KeyValuePair<string,string>("Content-Type","text/plain; charset=utf-8"));
				ctx.Resp.Body=Encoding.UTF8.GetBytes(e.Message);
			}
		}
		private static void CopyRemoteHeader34(HttpWebResponse rs,HttpCtx ctx,string name){
			string value=rs.Headers[name];
			if(!String.IsNullOrEmpty(value))ctx.Resp.Headers.Add(new KeyValuePair<string,string>(name,value));
		}

		internal static void ForwardVisitors29(HttpCtx ctx)
		{
			Uri origin=null;
			try
			{
				if(!VisitorGate.Admin(ctx))
				{
					ctx.Resp.Code=403;
					ctx.Resp.Headers.Add(new KeyValuePair<string,string>("Content-Type","application/json; charset=utf-8"));
					ctx.Resp.Body=Encoding.UTF8.GetBytes("{\"ok\":false,\"error\":\"仅本机桌面端可以转发远程聊天\"}");
					return;
				}
				string key=ctx.Req.Header("X-QS-Remote-Key","");
				origin=OriginFromToken34(key);
				if(!Lan.OnLink(origin.Host)||!String.IsNullOrEmpty(origin.UserInfo))
					throw new IOException("请选择局域网内的远程设备");

				string raw=ctx.Req.RawPath??"";
				int q=raw.IndexOf('?');
				string query=q<0?"":raw.Substring(q);
				byte[] body=null;
				if(ctx.Req.Method=="POST"||ctx.Req.Method=="PUT")
				{
					using(MemoryStream ms=new MemoryStream())
					{
						ctx.Req.BodyStream.CopyTo(ms);
						body=ms.ToArray();
					}
				}
				HttpWebRequest req=(HttpWebRequest)WebRequest.Create(new Uri(origin,"/api/visitors"+query));
				req.ServerCertificateValidationCallback=PeerCertificate28(origin);
				req.Method=ctx.Req.Method;
				req.Timeout=20000;
				req.ReadWriteTimeout=120000;
				req.AllowAutoRedirect=false;
				req.AutomaticDecompression=DecompressionMethods.GZip|DecompressionMethods.Deflate;
				req.UserAgent="XunDrop-V3-ChatBridge/3.0 (Windows NT 10.0; Win64; x64)";
				string auth=AuthorizationHeader34(origin);
				if(!String.IsNullOrEmpty(auth))req.Headers[HttpRequestHeader.Authorization]=auth;
				string browser=ctx.Req.Header("X-QS-Browser","");
				if(!String.IsNullOrEmpty(browser))req.Headers.Add("X-QS-Browser",browser);
				req.Headers.Add("X-QuickShare","1");
				string chatMeta=ctx.Req.Header("X-QS-Chat","");
				if(!String.IsNullOrEmpty(chatMeta))req.Headers.Add("X-QS-Chat",chatMeta);
				if(body!=null)
				{
					req.ContentType=ctx.Req.Header("Content-Type","application/json; charset=utf-8");
					req.ContentLength=body.Length;
					using(Stream os=req.GetRequestStream())os.Write(body,0,body.Length);
				}
				using(HttpWebResponse rs=(HttpWebResponse)req.GetResponse())
				using(Stream input=rs.GetResponseStream())
				using(MemoryStream ms=new MemoryStream())
				{
					input.CopyTo(ms);
					ctx.Resp.Code=(int)rs.StatusCode;
					ctx.Resp.Status=rs.StatusDescription;
					ctx.Resp.Headers.Add(new KeyValuePair<string,string>("Content-Type",rs.ContentType??"application/json; charset=utf-8"));
					CopyRemoteHeader34(rs,ctx,"Content-Disposition");
					ctx.Resp.Headers.Add(new KeyValuePair<string,string>("Cache-Control","no-store"));
					ctx.Resp.Body=ms.ToArray();
				}
			}
			catch(WebException we)
			{
				HttpWebResponse er=we.Response as HttpWebResponse;
				if(er!=null)
				{
					using(er)
					using(Stream input=er.GetResponseStream())
					using(MemoryStream ms=new MemoryStream())
					{
						input.CopyTo(ms);
						if(er.StatusCode==HttpStatusCode.Unauthorized&&origin!=null)ClearPassword34(origin);
						ctx.Resp.Code=(int)er.StatusCode;
						ctx.Resp.Status=er.StatusDescription;
						ctx.Resp.Headers.Add(new KeyValuePair<string,string>("Content-Type",er.ContentType??"application/json; charset=utf-8"));
						if(er.StatusCode==HttpStatusCode.Unauthorized)
							ctx.Resp.Headers.Add(new KeyValuePair<string,string>("X-QS-Remote-Auth","required"));
						ctx.Resp.Body=ms.ToArray();
					}
					return;
				}
				ctx.Resp.Code=502;
				ctx.Resp.Headers.Add(new KeyValuePair<string,string>("Content-Type","application/json; charset=utf-8"));
				ctx.Resp.Body=Encoding.UTF8.GetBytes("{\"ok\":false,\"error\":\"暂时无法连接对方聊天服务\"}");
			}
			catch(Exception ex)
			{
				ctx.Resp.Code=502;
				ctx.Resp.Headers.Add(new KeyValuePair<string,string>("Content-Type","application/json; charset=utf-8"));
				ctx.Resp.Body=Encoding.UTF8.GetBytes("{\"ok\":false,\"error\":"+MiniJson.Q(ex.Message)+"}");
			}
		}
	}
	internal static class Dav
	{
		public static void Handle(HttpCtx ctx)
		{
			Req req = ctx.Req;
			if (!string.IsNullOrEmpty(ctx.Cfg.Password) && !Pages.AuthOk(ctx))
			{
				string text = req.Header("Authorization", "");
				if (string.IsNullOrEmpty(text) || !text.ToLowerInvariant().StartsWith("basic"))
				{
					ctx.Resp.Code = 401;
					ctx.Resp.Status = "Unauthorized";
					ctx.Resp.Headers.Add(new KeyValuePair<string, string>("WWW-Authenticate", "Basic realm=\"LanDisk\""));
					ctx.Resp.Body = Encoding.UTF8.GetBytes("需要凭据");
					return;
				}
				ctx.Resp.Code = 401;
				ctx.Resp.Status = "Unauthorized";
				ctx.Resp.Headers.Add(new KeyValuePair<string, string>("WWW-Authenticate", "Basic realm=\"LanDisk\""));
				ctx.Resp.Body = Encoding.UTF8.GetBytes("密码错误");
				return;
			}
			if (!ctx.Cfg.Running)
			{
				ctx.Resp.Code = 503;
				ctx.Resp.Status = "Service Unavailable";
				ctx.Resp.Body = Encoding.UTF8.GetBytes("共享已关闭");
				return;
			}
			string text2 = RootAlias(ctx.Cfg, ctx.Req.Path) ?? MapRel(ctx.Req.Path);
			if (text2 == null)
			{
				ctx.Resp.Code = 404;
				ctx.Resp.Status = "Not Found";
				ctx.Resp.Body = Encoding.UTF8.GetBytes("bad path");
				return;
			}
			if (RootList(ctx.Cfg).Count == 0)
			{
				ctx.Resp.Code = 503;
				ctx.Resp.Status = "Service Unavailable";
				ctx.Resp.Body = Encoding.UTF8.GetBytes("未设置共享文件夹");
				return;
			}
			string text3 = Map(ctx.Cfg, text2);
			if (text3 == null || (text2 != "" && text3 == ""))
			{
				ctx.Resp.Code = 404;
				ctx.Resp.Status = "Not Found";
				ctx.Resp.Body = Encoding.UTF8.GetBytes("not found");
				return;
			}
			bool flag = ctx.Req.Method == "PUT" || ctx.Req.Method == "DELETE" || ctx.Req.Method == "MKCOL" || ctx.Req.Method == "MOVE" || ctx.Req.Method == "COPY" || ctx.Req.Method == "PROPPATCH";
			bool changing = req.Method == "DELETE" || req.Method == "MOVE" || req.Method == "COPY";
			if (text3 != "" && !FileActions.AllowedPath(ctx, text3, changing))
			{
				ctx.Cfg.Visitors.Reject(ctx, 403, "请使用网页验证访问权限");
				return;
			}
			if (flag && (text2.Trim('/') == "" || RootMap(ctx.Cfg).ContainsKey(text2.Trim('/'))))
			{
				ctx.Resp.Code = 403;
				ctx.Resp.Status = "Forbidden";
				return;
			}
			if (flag && !FileActions.Can(ctx.Cfg, text3, (ctx.Req.Method == "DELETE") ? 2 : ((ctx.Req.Method == "MKCOL" || (ctx.Req.Method == "PUT" && !File.Exists(text3))) ? 1 : 3)))
			{
				ctx.Resp.Code = 403;
				ctx.Resp.Status = "Forbidden";
				ctx.Resp.Body = Encoding.UTF8.GetBytes("共享为只读模式");
				return;
			}
			switch (ctx.Req.Method)
			{
			case "OPTIONS":
				Options(ctx);
				break;
			case "PROPFIND":
				PropFind(ctx, text2);
				break;
			case "PROPPATCH":
				PropPatch(ctx, text2);
				break;
			case "MKCOL":
				MkCol(ctx, text3);
				break;
			case "GET":
			case "HEAD":
				Get(ctx, text3, text2);
				break;
			case "PUT":
				Put(ctx, text3);
				break;
			case "DELETE":
				Delete(ctx, text3);
				break;
			case "MOVE":
				MoveCopy(ctx, ctx.Cfg, text3, true);
				break;
			case "COPY":
				MoveCopy(ctx, ctx.Cfg, text3, false);
				break;
			case "LOCK":
				Lock(ctx);
				break;
			case "UNLOCK":
				ctx.Resp.Code = 204;
				ctx.Resp.Status = "No Content";
				break;
			default:
				ctx.Resp.Code = 405;
				ctx.Resp.Status = "Method Not Allowed";
				ctx.Resp.Headers.Add(new KeyValuePair<string, string>("Allow", "OPTIONS, GET, HEAD, PUT, DELETE, PROPFIND, PROPPATCH, MKCOL, MOVE, COPY, LOCK, UNLOCK"));
				break;
			}
		}

		private static void Options(HttpCtx ctx)
		{
			ctx.Resp.Headers.Add(new KeyValuePair<string, string>("Allow", "OPTIONS, GET, HEAD, POST, PUT, DELETE, PROPFIND, PROPPATCH, MKCOL, MOVE, COPY, LOCK, UNLOCK"));
			ctx.Resp.Headers.Add(new KeyValuePair<string, string>("DAV", "1, 2"));
			ctx.Resp.Headers.Add(new KeyValuePair<string, string>("MS-Author-Via", "DAV"));
			ctx.Resp.Headers.Add(new KeyValuePair<string, string>("Accept-Ranges", "bytes"));
			ctx.Resp.Body = new byte[0];
		}

		public static bool IsEndpoint(string p)
		{
			if (!(p == "/dav") && !p.StartsWith("/dav/") && !(p == "/mnt") && !p.StartsWith("/mnt/"))
			{
				return p.StartsWith("/DavWWWRoot/");
			}
			return true;
		}

		public static string RootAlias(Config cfg, string p)
		{
			if (!p.StartsWith("/") || p == "/" || IsEndpoint(p))
			{
				return null;
			}
			string text = Uri.UnescapeDataString(p.Substring(1));
			string text2 = text.Split('/')[0];
			switch (text2)
			{
			case "files":
			case "api":
			case "":
				return null;
			default:
				if (!RootMap(cfg).ContainsKey(text2))
				{
					return null;
				}
				return text;
			}
		}

		public static string MapRel(string path)
		{
			string text = path;
			if (text.StartsWith("/DavWWWRoot/", StringComparison.OrdinalIgnoreCase))
			{
				text = text.Substring("/DavWWWRoot".Length);
			}
			text = Uri.UnescapeDataString(text);
			if (text.StartsWith("/dav", StringComparison.OrdinalIgnoreCase))
			{
				string text2 = ((text.Length > 4) ? text.Substring(4) : "/");
				return text2.TrimStart('/');
			}
			if (text.StartsWith("/mnt/", StringComparison.OrdinalIgnoreCase))
			{
				return text.Substring(5).TrimEnd('/');
			}
			if (text.Equals("/mnt", StringComparison.OrdinalIgnoreCase))
			{
				return "";
			}
			if (text == "/" || text == "")
			{
				return "";
			}
			return null;
		}

		public static string SafeJoin(string root, string rel)
		{
			try
			{
				string text = Path.GetFullPath(root).TrimEnd('\\') + "\\";
				string fullPath = Path.GetFullPath(Path.Combine(text, (rel == null || rel == "") ? "." : rel.Replace('/', '\\')));
				string text2 = (fullPath.EndsWith("\\") ? fullPath : (fullPath + "\\"));
				if (!text2.StartsWith(text, StringComparison.OrdinalIgnoreCase))
				{
					return null;
				}
				return fullPath;
			}
			catch
			{
				return null;
			}
		}

		public static List<string> RootList(Config cfg)
		{
			List<string> list = new List<string>();
			foreach (string item in cfg.Folders())
			{
				string text = item.TrimEnd('\\');
				if (text.Length == 2 && text[1] == ':')
				{
					text += "\\";
				}
				if (text.Length < 2)
				{
					continue;
				}
				bool flag = false;
				for (int i = 0; i < list.Count; i++)
				{
					if (string.Equals(list[i], text, StringComparison.OrdinalIgnoreCase))
					{
						flag = true;
						break;
					}
				}
				if (!flag)
				{
					list.Add(text);
				}
			}
			return list;
		}

		internal static readonly object RuntimeRootGate30 = new object();
		internal static readonly Dictionary<string, string> RuntimeRoots30 = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

		internal static void SetRuntimeRoot30(string key, string path)
		{
			if(string.IsNullOrWhiteSpace(key)||string.IsNullOrWhiteSpace(path))return;
			key=key.Trim();
			path=Path.GetFullPath(path);
			lock(RuntimeRootGate30)RuntimeRoots30[key]=path;
		}

		internal static void RemoveRuntimeRoot30(string key)
		{
			if(string.IsNullOrWhiteSpace(key))return;
			lock(RuntimeRootGate30)RuntimeRoots30.Remove(key.Trim());
		}

		internal static void ClearRuntimeRoots30()
		{
			lock(RuntimeRootGate30)RuntimeRoots30.Clear();
		}

		public static Dictionary<string, string> RootMap(Config cfg)
		{
			Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
			foreach (string item in RootList(cfg))
			{
				string text = Path.GetFileName(item.TrimEnd('\\'));
				if (string.IsNullOrEmpty(text))
				{
					text = item.Replace(":", "").Replace("\\", "");
				}
				string key = text;
				int num = 2;
				while (dictionary.ContainsKey(key))
				{
					key = text + " (" + num + ")";
					num++;
				}
				dictionary[key] = item;
			}
			lock(RuntimeRootGate30)
			{
				foreach(KeyValuePair<string,string> extra in RuntimeRoots30)
				{
					if(!dictionary.ContainsKey(extra.Key)&&Directory.Exists(extra.Value))dictionary[extra.Key]=extra.Value;
				}
			}
			return dictionary;
		}

		public static string Resolve(Config cfg, string rel, out string rest, out string shareName)
		{
			rest = "";
			shareName = "";
			string text = (rel ?? "").Replace('\\', '/').Trim('/');
			if (text == "")
			{
				return "";
			}
			Dictionary<string, string> dictionary = RootMap(cfg);
			int num = text.IndexOf('/');
			string text2 = ((num < 0) ? text : text.Substring(0, num));
			string text3 = ((num < 0) ? "" : text.Substring(num + 1));
			string value;
			if (!dictionary.TryGetValue(text2, out value))
			{
				return null;
			}
			shareName = text2;
			rest = text3;
			return value;
		}

		public static string Map(Config cfg, string rel)
		{
			string rest;
			string shareName;
			string text = Resolve(cfg, rel, out rest, out shareName);
			if (text == null)
			{
				return null;
			}
			if (text == "")
			{
				return "";
			}
			return SafeJoin(text, rest);
		}

		public static string FirstShareName(Config cfg)
		{
			using (Dictionary<string, string>.KeyCollection.Enumerator enumerator = RootMap(cfg).Keys.GetEnumerator())
			{
				if (enumerator.MoveNext())
				{
					return enumerator.Current;
				}
			}
			return "";
		}

		private static string Esc(string s)
		{
			return s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;")
				.Replace("\"", "&quot;");
		}

		private static string HrefBase(HttpCtx ctx)
		{
			try
			{
				string text = ctx.Req.Path ?? "";
				if (!IsEndpoint(text))
				{
					return "";
				}
				if (text.StartsWith("/DavWWWRoot/", StringComparison.OrdinalIgnoreCase))
				{
					text = text.Substring("/DavWWWRoot".Length);
				}
				if (text.StartsWith("/mnt", StringComparison.OrdinalIgnoreCase))
				{
					return "/mnt";
				}
			}
			catch
			{
			}
			return "/dav";
		}

		private static string HrefFor(HttpCtx ctx, string rel)
		{
			string text = HrefBase(ctx) + "/" + rel.Replace('\\', '/');
			StringBuilder stringBuilder = new StringBuilder();
			string[] array = text.Split('/');
			for (int i = 0; i < array.Length; i++)
			{
				if (i > 0)
				{
					stringBuilder.Append('/');
				}
				if (array[i].Length > 0)
				{
					stringBuilder.Append(Uri.EscapeDataString(array[i]));
				}
			}
			string text2 = stringBuilder.ToString();
			if ((rel.EndsWith("/") || rel == "") && !text2.EndsWith("/"))
			{
				text2 += "/";
			}
			return text2;
		}

		private static string EntryXml(Config cfg, string rel, string href)
		{
			string text = Map(cfg, rel);
			if (text == null)
			{
				return "";
			}
			bool flag = text == "" || Directory.Exists(text);
			if (flag && !href.EndsWith("/"))
			{
				href += "/";
			}
			DateTime dateTime = ((!flag) ? File.GetLastWriteTimeUtc(text) : ((text == "") ? DateTime.UtcNow : Directory.GetLastWriteTimeUtc(text)));
			DateTime dateTime2 = ((!flag) ? File.GetCreationTimeUtc(text) : ((text == "") ? DateTime.UtcNow : Directory.GetCreationTimeUtc(text)));
			StringBuilder stringBuilder = new StringBuilder();
			stringBuilder.Append("<D:response><D:href>").Append(Esc(href)).Append("</D:href><D:propstat><D:prop>");
			if (flag)
			{
				stringBuilder.Append("<D:resourcetype><D:collection xmlns:D=\"DAV:\"/></D:resourcetype>");
			}
			else
			{
				stringBuilder.Append("<D:resourcetype/>");
			}
			stringBuilder.Append("<D:getlastmodified>").Append(dateTime.ToString("r")).Append("</D:getlastmodified>");
			stringBuilder.Append("<D:creationdate>").Append(dateTime2.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'")).Append("</D:creationdate>");
			stringBuilder.Append("<D:getetag>\"").Append(Esc(rel.GetHashCode().ToString("x8") + "-" + dateTime.Ticks.ToString("x"))).Append("\"</D:getetag>");
			if (!flag)
			{
				FileInfo fileInfo = new FileInfo(text);
				if (!fileInfo.Exists)
				{
					return "";
				}
				stringBuilder.Append("<D:getcontentlength>").Append(fileInfo.Length).Append("</D:getcontentlength>");
				stringBuilder.Append("<D:getcontenttype>").Append(Esc(Pages.MimeOf(text))).Append("</D:getcontenttype>");
			}
			stringBuilder.Append("<D:supportedlock><D:lockentry><D:lockscope><D:exclusive/></D:lockscope><D:locktype><D:write/></D:locktype></D:lockentry></D:supportedlock>");
			stringBuilder.Append("<D:lockdiscovery/>");
			stringBuilder.Append("<D:displayname>").Append(Esc((rel == "") ? "" : Path.GetFileName(rel.TrimEnd('/')))).Append("</D:displayname>");
			stringBuilder.Append("</D:prop><D:status>HTTP/1.1 200 OK</D:status></D:propstat></D:response>");
			return stringBuilder.ToString();
		}

		private static void PropFind(HttpCtx ctx, string rel)
		{
			string text = Map(ctx.Cfg, rel);
			if (text == null)
			{
				ctx.Resp.Code = 404;
				ctx.Resp.Status = "Not Found";
				return;
			}
			if (text != "" && !Directory.Exists(text) && !File.Exists(text))
			{
				ctx.Resp.Code = 404;
				ctx.Resp.Status = "Not Found";
				ctx.Resp.Body = new byte[0];
				return;
			}
			string text2 = ctx.Req.Header("Depth", "1");
			int num = ((!(text2 == "0")) ? 1 : 0);
			StringBuilder stringBuilder = new StringBuilder();
			stringBuilder.Append("<?xml version=\"1.0\" encoding=\"UTF-8\"?><D:multistatus xmlns:D=\"DAV:\">");
			string href = HrefFor(ctx, rel);
			stringBuilder.Append(EntryXml(ctx.Cfg, rel, href));
			if (num == 1 && text == "")
			{
				foreach (string key in RootMap(ctx.Cfg).Keys)
				{
					stringBuilder.Append(EntryXml(ctx.Cfg, key, HrefFor(ctx, key)));
				}
			}
			else if (num == 1 && Directory.Exists(text))
			{
				List<string> list = new List<string>();
				try
				{
					string[] directories = Directory.GetDirectories(text);
					foreach (string text3 in directories)
					{
						if (!FileActions.RecycleFolder(text3))
						{
							list.Add(text3);
						}
					}
				}
				catch
				{
				}
				List<string> list2 = new List<string>();
				try
				{
					string[] files = Directory.GetFiles(text);
					foreach (string item in files)
					{
						list2.Add(item);
					}
				}
				catch
				{
				}
				list.Sort(StringComparer.OrdinalIgnoreCase);
				list2.Sort(StringComparer.OrdinalIgnoreCase);
				foreach (string item2 in list)
				{
					string rel2 = ((rel == "") ? Path.GetFileName(item2) : (rel.TrimEnd('/') + "/" + Path.GetFileName(item2)));
					stringBuilder.Append(EntryXml(ctx.Cfg, rel2, HrefFor(ctx, rel2)));
				}
				foreach (string item3 in list2)
				{
					string rel3 = ((rel == "") ? Path.GetFileName(item3) : (rel.TrimEnd('/') + "/" + Path.GetFileName(item3)));
					stringBuilder.Append(EntryXml(ctx.Cfg, rel3, HrefFor(ctx, rel3)));
				}
			}
			stringBuilder.Append("</D:multistatus>");
			ctx.Resp.Code = 207;
			ctx.Resp.Status = "Multi-Status";
			ctx.Resp.Headers.Add(new KeyValuePair<string, string>("Content-Type", "text/xml; charset=utf-8"));
			ctx.Resp.Body = Encoding.UTF8.GetBytes(stringBuilder.ToString());
		}

		private static void PropPatch(HttpCtx ctx, string rel)
		{
			try
			{
				if (ctx.Req.BodyLen != 0)
				{
					byte[] array = new byte[65536];
					if (ctx.Req.BodyLen < 0)
					{
						while (ctx.Req.BodyStream.Read(array, 0, array.Length) > 0)
						{
						}
					}
					else
					{
						long num = ctx.Req.BodyLen;
						while (num > 0)
						{
							int num2 = ctx.Req.BodyStream.Read(array, 0, (int)Math.Min(array.Length, num));
							if (num2 > 0)
							{
								num -= num2;
								continue;
							}
							break;
						}
					}
				}
			}
			catch
			{
			}
			ctx.Resp.Code = 207;
			ctx.Resp.Status = "Multi-Status";
			ctx.Resp.Headers.Add(new KeyValuePair<string, string>("Content-Type", "text/xml; charset=utf-8"));
			ctx.Resp.Body = Encoding.UTF8.GetBytes("<?xml version=\"1.0\" encoding=\"UTF-8\"?><D:multistatus xmlns:D=\"DAV:\"><D:response><D:href>" + Esc(HrefFor(ctx, rel)) + "</D:href><D:propstat><D:prop/><D:status>HTTP/1.1 200 OK</D:status></D:propstat></D:response></D:multistatus>");
		}

		private static void MkCol(HttpCtx ctx, string full)
		{
			try
			{
				if (Directory.Exists(full) || File.Exists(full))
				{
					ctx.Resp.Code = 405;
					ctx.Resp.Status = "Method Not Allowed";
					return;
				}
				Directory.CreateDirectory(full);
				ctx.Cfg.Visitors.Change(ctx, "新建文件夹", full);
				ctx.Resp.Code = 201;
				ctx.Resp.Status = "Created";
			}
			catch (Exception ex)
			{
				ctx.Resp.Code = 403;
				ctx.Resp.Status = "Forbidden";
				ctx.Resp.Body = Encoding.UTF8.GetBytes(ex.Message);
			}
		}

		private static void Get(HttpCtx ctx, string full, string rel)
		{
			if (Directory.Exists(full))
			{
				ctx.Resp.Code = 200;
				ctx.Resp.Headers.Add(new KeyValuePair<string, string>("Content-Type", "text/html; charset=utf-8"));
				ctx.Resp.Body = Encoding.UTF8.GetBytes(Pages.DavDirPage(ctx, rel));
				return;
			}
			if (!File.Exists(full))
			{
				ctx.Resp.Code = 404;
				ctx.Resp.Status = "Not Found";
				ctx.Resp.Body = Encoding.UTF8.GetBytes("not found");
				return;
			}
			FileStream fileStream = null;
			try
			{
				fileStream = new FileStream(full, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
			}
			catch
			{
				ctx.Resp.Code = 403;
				ctx.Resp.Status = "Forbidden";
				return;
			}
			long length = fileStream.Length;
			ctx.Resp.Headers.Add(new KeyValuePair<string, string>("Accept-Ranges", "bytes"));
			Pages.ProtectDownload(ctx, full);
			ctx.Resp.Headers.Add(new KeyValuePair<string, string>("Content-Type", Pages.MimeOf(full)));
			ctx.Resp.Headers.Add(new KeyValuePair<string, string>("Last-Modified", File.GetLastWriteTimeUtc(full).ToString("r")));
			ctx.Resp.Headers.Add(new KeyValuePair<string, string>("ETag", "\"" + rel.GetHashCode().ToString("x8") + "-" + length.ToString("x") + "\""));
			string value = "inline; filename*=UTF-8''" + Uri.EscapeDataString(Path.GetFileName(full));
			ctx.Resp.Headers.Add(new KeyValuePair<string, string>("Content-Disposition", value));
			string text = ctx.Req.Header("Range", "");
			if (text.StartsWith("bytes=", StringComparison.OrdinalIgnoreCase))
			{
				string text2 = text.Substring(6).Split(',')[0].Trim();
				long num = 0L;
				long num2 = length - 1;
				bool flag = false;
				if (text2.StartsWith("-"))
				{
					long result;
					if (long.TryParse(text2.Substring(1), out result))
					{
						num = Math.Max(0L, length - result);
						flag = true;
					}
				}
				else
				{
					string[] array = text2.Split('-');
					long result2;
					if (long.TryParse(array[0], out result2))
					{
						num = result2;
						long result3;
						if (array.Length > 1 && long.TryParse(array[1], out result3))
						{
							num2 = Math.Min(result3, length - 1);
						}
						flag = num < length;
					}
				}
				if (flag && num <= num2)
				{
					ctx.Resp.Code = 206;
					ctx.Resp.Status = "Partial Content";
					ctx.Resp.Headers.Add(new KeyValuePair<string, string>("Content-Range", "bytes " + num + "-" + num2 + "/" + length));
					ctx.Resp.Stream = fileStream;
					ctx.Resp.StreamOffset = num;
					ctx.Resp.StreamCount = num2 - num + 1;
				}
				else
				{
					ctx.Resp.Code = 416;
					ctx.Resp.Status = "Requested Range Not Satisfiable";
					fileStream.Close();
				}
			}
			else
			{
				ctx.Resp.Stream = fileStream;
				ctx.Resp.StreamOffset = 0L;
				ctx.Resp.StreamCount = length;
			}
		}

		private static void Put(HttpCtx ctx, string full)
		{
			try
			{
				if (string.IsNullOrEmpty(full) || full == "")
				{
					ctx.Resp.Code = 409;
					ctx.Resp.Status = "Conflict";
					ctx.Resp.Body = Encoding.UTF8.GetBytes("请写进具体共享文件夹（如 /mnt/aa/）");
					return;
				}
				if (Directory.Exists(full))
				{
					ctx.Resp.Code = 409;
					ctx.Resp.Status = "Conflict";
					return;
				}
				string directoryName = Path.GetDirectoryName(full);
				if (!Directory.Exists(directoryName))
				{
					Directory.CreateDirectory(directoryName);
				}
				string text = Path.Combine(directoryName, ".quickshare-" + Guid.NewGuid().ToString("N") + ".part");
				try
				{
					using (FileStream fileStream = new FileStream(text, FileMode.CreateNew, FileAccess.Write, FileShare.None))
					{
						byte[] array = new byte[65536];
						long num = ctx.Req.BodyLen;
						while (true)
						{
							int count;
							if (num < 0)
							{
								count = array.Length;
							}
							else
							{
								if (num == 0)
								{
									break;
								}
								count = (int)Math.Min(array.Length, num);
							}
							int num2 = ctx.Req.BodyStream.Read(array, 0, count);
							if (num2 <= 0)
							{
								break;
							}
							fileStream.Write(array, 0, num2);
							if (num > 0)
							{
								num -= num2;
							}
						}
						if (num > 0)
						{
							throw new EndOfStreamException();
						}
					}
					bool flag = File.Exists(full);
					if (flag)
					{
						File.Replace(text, full, null);
					}
					else
					{
						File.Move(text, full);
					}
					ctx.Cfg.Visitors.Change(ctx, flag ? "覆盖写入" : "新建文件", full);
				}
				finally
				{
					if (File.Exists(text))
					{
						File.Delete(text);
					}
				}
				ctx.Resp.Code = 201;
				ctx.Resp.Status = "Created";
			}
			catch (Exception ex)
			{
				ctx.Resp.Code = 403;
				ctx.Resp.Status = "Forbidden";
				ctx.Resp.Body = Encoding.UTF8.GetBytes(ex.Message);
			}
		}

		private static void Delete(HttpCtx ctx, string full)
		{
			try
			{
				if (!FileActions.AllowedPath(ctx, full, true) || !FileActions.Can(ctx.Cfg, full, 2) || RootMap(ctx.Cfg).Values.Any((string x) => Path.GetFullPath(x).TrimEnd('\\').Equals(Path.GetFullPath(full).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)))
				{
					ctx.Cfg.Visitors.Reject(ctx, 403, "禁止删除");
					return;
				}
				bool flag = Directory.Exists(full);
				if (!flag && !File.Exists(full))
				{
					ctx.Resp.Code = 404;
					ctx.Resp.Status = "Not Found";
					return;
				}
				HostDelete.Remove(full, flag);
				ctx.Cfg.Visitors.Deleted(ctx, full, flag);
				ctx.Resp.Code = 204;
				ctx.Resp.Status = "No Content";
			}
			catch (Exception ex)
			{
				ctx.Resp.Code = 403;
				ctx.Resp.Status = "Forbidden";
				ctx.Resp.Body = Encoding.UTF8.GetBytes(ex.Message);
			}
		}

		private static void MoveCopy(HttpCtx ctx, Config cfg, string srcFull, bool move)
		{
			string text = ctx.Req.Header("Destination", "");
			string text2 = null;
			if (!string.IsNullOrEmpty(text))
			{
				string text3 = text;
				if (text3.StartsWith("http", StringComparison.OrdinalIgnoreCase))
				{
					try
					{
						text3 = new Uri(text3).AbsolutePath;
					}
					catch
					{
						text3 = "";
					}
				}
				text2 = RootAlias(cfg, text3) ?? MapRel(text3);
			}
			if (text2 == null)
			{
				ctx.Resp.Code = 400;
				ctx.Resp.Status = "Bad Request";
				return;
			}
			string text4 = Map(cfg, text2);
			if (!FileActions.AllowedPath(ctx, text4, true) || !FileActions.Can(cfg, text4, 3) || text4 == null || text4 == "" || RootMap(cfg).ContainsKey(text2.Trim('/')))
			{
				ctx.Resp.Code = 403;
				ctx.Resp.Status = "Forbidden";
				return;
			}
			try
			{
				bool flag = File.Exists(text4);
				if (move)
				{
					if (Directory.Exists(srcFull))
					{
						Directory.Move(srcFull, text4);
					}
					else
					{
						if (!File.Exists(srcFull))
						{
							ctx.Resp.Code = 404;
							ctx.Resp.Status = "Not Found";
							return;
						}
						if (File.Exists(text4))
						{
							if (ctx.Req.Header("Overwrite", "T") == "F")
							{
								ctx.Resp.Code = 412;
								ctx.Resp.Status = "Precondition Failed";
								return;
							}
							File.Replace(srcFull, text4, null);
							ctx.Cfg.Visitors.Change(ctx, "移动并覆盖", srcFull, text4);
							ctx.Resp.Code = 204;
							ctx.Resp.Status = "No Content";
							return;
						}
						File.Move(srcFull, text4);
					}
				}
				else if (Directory.Exists(srcFull))
				{
					CopyDir(ctx, srcFull, text4);
				}
				else
				{
					if (!File.Exists(srcFull))
					{
						ctx.Resp.Code = 404;
						ctx.Resp.Status = "Not Found";
						return;
					}
					File.Copy(srcFull, text4, true);
				}
				ctx.Cfg.Visitors.Change(ctx, (!move) ? (flag ? "复制并覆盖" : "复制") : ((Path.GetDirectoryName(srcFull) == Path.GetDirectoryName(text4)) ? "重命名" : "移动"), srcFull, text4);
				ctx.Resp.Code = 201;
				ctx.Resp.Status = "Created";
			}
			catch (Exception ex)
			{
				ctx.Resp.Code = 403;
				ctx.Resp.Status = "Forbidden";
				ctx.Resp.Body = Encoding.UTF8.GetBytes(ex.Message);
			}
		}

		private static void CopyDir(HttpCtx ctx, string src, string dst)
		{
			FileActions.Demand(ctx, src);
			FileActions.Demand(ctx, dst);
			if (dst.StartsWith(src.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase))
			{
				throw new IOException("目标不能位于源目录中");
			}
			Directory.CreateDirectory(dst);
			string[] directories = Directory.GetDirectories(src);
			foreach (string text in directories)
			{
				CopyDir(ctx, text, Path.Combine(dst, Path.GetFileName(text)));
			}
			string[] files = Directory.GetFiles(src);
			foreach (string text2 in files)
			{
				string text3 = Path.Combine(dst, Path.GetFileName(text2));
				FileActions.Demand(ctx, text2);
				FileActions.Demand(ctx, text3);
				File.Copy(text2, text3, true);
			}
		}

		private static void Lock(HttpCtx ctx)
		{
			try
			{
				if (ctx.Req.BodyLen != 0)
				{
					byte[] array = new byte[8192];
					if (ctx.Req.BodyLen < 0)
					{
						while (ctx.Req.BodyStream.Read(array, 0, array.Length) > 0)
						{
						}
					}
					else
					{
						long num = ctx.Req.BodyLen;
						while (num > 0)
						{
							int num2 = ctx.Req.BodyStream.Read(array, 0, (int)Math.Min(array.Length, num));
							if (num2 > 0)
							{
								num -= num2;
								continue;
							}
							break;
						}
					}
				}
			}
			catch
			{
			}
			string text = "opaquelocktoken:" + Guid.NewGuid().ToString("D");
			ctx.Resp.Code = 200;
			ctx.Resp.Status = "OK";
			ctx.Resp.Headers.Add(new KeyValuePair<string, string>("Content-Type", "text/xml; charset=utf-8"));
			ctx.Resp.Headers.Add(new KeyValuePair<string, string>("Lock-Token", "<" + text + ">"));
			ctx.Resp.Body = Encoding.UTF8.GetBytes("<?xml version=\"1.0\" encoding=\"UTF-8\"?><D:prop xmlns:D=\"DAV:\"><D:lockdiscovery><D:activelock><D:locktype><D:write/></D:locktype><D:lockscope><D:exclusive/></D:lockscope><D:depth>0</D:depth><D:owner></D:owner><D:timeout>Second-3600</D:timeout><D:locktoken><D:href>" + text + "</D:href></D:locktoken></D:activelock></D:lockdiscovery></D:prop>");
		}
	}
	internal static class Api
	{
		public static void Handle(HttpCtx ctx)
		{
			string path = ctx.Req.Path;
			if (path == "/api/items" && ctx.Req.Header("X-QS-Part", "") != "")
			{
				try
				{
					Dictionary<string, object> dictionary = MiniJson.Parse(Uri.UnescapeDataString(ctx.Req.Header("X-QS-Part", ""))) as Dictionary<string, object>;
					if (dictionary == null || ctx.Req.BodyLen > 4194304)
					{
						throw new IOException("分片无效");
					}
					long result = ctx.Req.BodyLen;
					object value;
					if (dictionary.TryGetValue("partSize", out value) && !long.TryParse(Convert.ToString(value), out result))
					{
						throw new IOException("分片大小无效");
					}
					if (result < 0 || result > 4194304 || (ctx.Req.BodyLen >= 0 && result != ctx.Req.BodyLen))
					{
						throw new IOException("浏览器发送的数据长度不符，请重新选择原片");
					}
					if(dictionary.ContainsKey("sink4")){Reply(ctx,FileActions.Sink4(ctx,dictionary,result));return;}
                    dictionary["partSize"] = result;
					dictionary["op"] = "chunk";
					Reply(ctx, FileActions.Run(ctx, dictionary));
					return;
				}
				catch (Exception ex)
				{
					Reply(ctx, "{\"ok\":false,\"error\":" + MiniJson.Q((ex is IOException && !ex.Message.Contains("\\")) ? ex.Message : "上传失败，请检查权限和磁盘空间") + "}");
					return;
				}
			}
			Dictionary<string, object> dictionary2 = null;
			if (ctx.Req.BodyLen > 0 && path != "/api/upload")
			{
				try
				{
					byte[] array;
					int num2 = 0;
					if (ctx.Req.BodyData != null)
					{
						array = ctx.Req.BodyData;
						num2 = array.Length;
					}
					else
					{
						array = new byte[ctx.Req.BodyLen];
						long num = ctx.Req.BodyLen;
						while (num > 0)
						{
							int num3 = ctx.Req.BodyStream.Read(array, num2, (int)Math.Min(num, array.Length - num2));
							if (num3 <= 0) break;
							num2 += num3;
							num -= num3;
						}
					}
                    string chatMeta=ctx.Req.Header("X-QS-Chat","");
                    if(path=="/api/visitors" && chatMeta!=""){
                        if(num2!=array.Length)throw new IOException("附件不完整");
                        dictionary2=MiniJson.Parse(Uri.UnescapeDataString(chatMeta)) as Dictionary<string,object>;
                        if(dictionary2!=null){
                            dictionary2["op"]=dictionary2.ContainsKey("step")?"chat4":"chat";
                            dictionary2["binary28"]=array;
                        }
                    }else dictionary2 = MiniJson.Parse(Encoding.UTF8.GetString(array, 0, num2)) as Dictionary<string, object>;
				}
				catch
				{
				}
			}
			if (dictionary2 == null)
			{
				dictionary2 = new Dictionary<string, object>();
			}
			switch (path)
			{
			case "/api/visitors":
				ctx.Cfg.Visitors.Handle(ctx, dictionary2);
				break;
			case "/api/appearance":
				try
				{
					Reply(ctx, Appearance.Run(ctx, dictionary2, true));
					break;
				}
				catch
				{
					ctx.Cfg.Visitors.Reject(ctx, 403, "同步失败，请刷新后重试");
					break;
				}
			case "/api/items":
				try
				{
					string text = FileActions.Run(ctx, dictionary2);
					if (text != null)
					{
						Reply(ctx, text);
					}
					break;
				}
				catch (FileActions.Challenge challenge)
				{
					Reply(ctx, challenge.Json());
					break;
				}
				catch (Exception ex2)
				{
					Reply(ctx, "{\"ok\":false,\"error\":" + MiniJson.Q((ex2 is IOException && !ex2.Message.Contains("\\")) ? ex2.Message : "操作未完成，请检查权限、文件占用或剩余空间") + "}");
					break;
				}
			case "/api/state":
			{
				Config cfg = ctx.Cfg;
				StringBuilder stringBuilder = new StringBuilder();
				stringBuilder.Append("{\"ip\":\"").Append(Util.LocalIP()).Append("\",\"name\":")
					.Append(MiniJson.Q(cfg.Name));
				stringBuilder.Append(",\"os\":\"windows\",\"version\":\"3.0\",\"port\":").Append((ctx.Ui == null) ? int.Parse(ctx.LocalPortStr) : ((HttpServer)ctx.Ui.Tag).Port);
				stringBuilder.Append(",\"running\":").Append(cfg.Running ? "true" : "false");
				stringBuilder.Append(",\"share\":").Append(MiniJson.Q(cfg.FirstFolder()));
				stringBuilder.Append(",\"shareName\":").Append(MiniJson.Q((cfg.FirstFolder() == "") ? "" : Path.GetFileName(cfg.FirstFolder().TrimEnd('\\'))));
				stringBuilder.Append(",\"shares\":[");
				List<string> list = cfg.Folders();
				for (int num9 = 0; num9 < list.Count; num9++)
				{
					if (num9 > 0)
					{
						stringBuilder.Append(",");
					}
					stringBuilder.Append(MiniJson.Q(list[num9]));
				}
				stringBuilder.Append("],\"allowWrite\":").Append(cfg.AllowWrite ? "true" : "false");
				stringBuilder.Append(",\"autostart\":").Append(Autostart.IsSet() ? "true" : "false");
					stringBuilder.Append(",\"hasPassword\":").Append((cfg.Password == "") ? "false" : "true");
				stringBuilder.Append(",\"shareAuthority\":").Append(MiniJson.Q((ctx.Ui == null) ? "" : ctx.Ui.ShareAuthority()));
				stringBuilder.Append(",\"httpsPort\":").Append((ctx.Ui != null) ? ctx.Ui.TlsPort() : 0);
				stringBuilder.Append(",\"mounted\":").Append((Disk272.Count > 0) ? "true" : "false");
				stringBuilder.Append(",\"mountedDrive\":").Append(MiniJson.Q(Disk272.First ?? ""));
				stringBuilder.Append(",\"peers\":[");
				List<PeerItem> list2 = ctx.Ui==null?new List<PeerItem>():ctx.Ui.CurrentPeers();
				for (int num10 = 0; num10 < list2.Count; num10++)
				{
					PeerItem peerItem = list2[num10];
					if (num10 > 0)
					{
						stringBuilder.Append(",");
					}
					string peerDisplayName29 = VisitorGate.DisplayName29(cfg, peerItem.Ip, "", peerItem.Name);
					stringBuilder.Append("{\"name\":").Append(MiniJson.Q(peerDisplayName29)).Append(",\"ip\":")
						.Append(MiniJson.Q(peerItem.Ip))
						.Append(",\"port\":")
						.Append(peerItem.Port);
					stringBuilder.Append(",\"share\":").Append(MiniJson.Q(peerItem.Share)).Append(",\"online\":")
						.Append(peerItem.Online ? "true" : "false")
						.Append("}");
				}
				stringBuilder.Append("]}");
				ctx.Resp.Headers.Add(new KeyValuePair<string, string>("Content-Type", "application/json; charset=utf-8"));
				ctx.Resp.Body = Encoding.UTF8.GetBytes(stringBuilder.ToString());
				break;
			}
			case "/api/toggle":
			{
				object value8;
				bool flag4 = dictionary2.TryGetValue("running", out value8) && value8 is bool && (bool)value8;
				ctx.Cfg.Running = flag4;
				if (!flag4)
				{
					ctx.Cfg.Visitors.Stop();
                    Disk272.Release(false,true);
				}
				ctx.Cfg.Save();
				ctx.Ui.InvokeIfRequired(delegate
				{
					ctx.Ui.RefreshState();
				});
				Reply(ctx, "{\"ok\":true,\"running\":" + (flag4 ? "true" : "false") + "}");
				break;
			}
			case "/api/folder":
			{
				object value7;
				string text20 = (dictionary2.TryGetValue("path", out value7) ? (value7 as string) : null);
				if (string.IsNullOrEmpty(text20) || !Directory.Exists(text20))
				{
					Reply(ctx, "{\"error\":\"路径不存在\",\"ok\":false}");
					break;
				}
				ctx.Cfg.SetFolders(new List<string> { text20 });
				ctx.Cfg.Save();
				ctx.Ui.InvokeIfRequired(delegate
				{
					ctx.Ui.RefreshState();
				});
				Reply(ctx, "{\"ok\":true}");
				break;
			}
			case "/api/mapped-folders":
   case "/api/unmap-folder":
   case "/api/map-folder":
    if((!VisitorGate.IsLocalRequest(ctx)&&!(ctx.Ui!=null&&ctx.Req.RemoteIp=="127.0.0.1"&&ctx.Req.LocalIp=="127.0.0.1"&&ctx.Req.Header("Origin","")=="http://127.0.0.1:"+ctx.LocalPortStr))||!VisitorGate.Admin(ctx)||ctx.Req.Header("X-QuickShare","")!="1"){ctx.Cfg.Visitors.Reject(ctx,403,"请从主机客户端打开共享链接后操作");return;}
    try{
     if(path=="/api/mapped-folders"){Reply(ctx,Disk272.Status());return;}
     var rel=dictionary2["path"] as string;var drive=dictionary2["drive"] as string;
     if(path=="/api/unmap-folder")Disk272.Disconnect(drive,rel);
     else{
      if(!ctx.Cfg.Running)throw new IOException("共享已关闭");
      string dir=FileActions.Resolve(ctx.Cfg,rel);
      if(!Directory.Exists(dir)||!FileActions.AllowedPath(ctx,dir))throw new IOException("目录不可用");
      var ipService=ctx.Ui==null?null:ctx.Ui.Tag as HttpServer;
      int result=Disk272.Connect(drive,ipService==null?ctx.LocalPortStr:ipService.Port.ToString(),rel,ctx.Cfg,ipService==null||ipService.Tls);
      if(result!=0)throw new IOException("映射失败 ("+result+") "+new System.ComponentModel.Win32Exception(result).Message+"。请检查盘符、WebClient 服务、证书及共享凭据。");
     }
     if(ctx.Ui!=null)ctx.Ui.InvokeIfRequired(ctx.Ui.RefreshDrives272);
     Reply(ctx,Disk272.Status());
    }catch(Exception ex){Reply(ctx,"{\"ok\":false,\"error\":"+MiniJson.Q(ex.Message)+"}");}
    return;
   case "/api/mount":
			{
				object value5;
				string text19 = (dictionary2.TryGetValue("ip", out value5) ? (value5 as string) : ctx.Cfg.LastIp);
				int num11 = (dictionary2.TryGetValue("port", out value5) ? Convert.ToInt32((long)value5) : ctx.Cfg.LastPort);
				string key = text19 + ":" + num11;
				string value6;
				string peerAuth = (ctx.Cfg.PeerPw.TryGetValue(key, out value6) ? MountManager.BasicAuth("guest", value6) : null);
				MountManager.Result result2 = MountManager.Mount(text19, num11, ctx.Cfg, peerAuth);
				ctx.Ui.InvokeIfRequired(delegate
				{
					ctx.Ui.RefreshState();
				});
				Reply(ctx, "{\"ok\":" + (result2.Ok ? "true" : "false") + ",\"message\": " + MiniJson.Q(result2.Message) + ",\"detail\": " + MiniJson.Q(result2.Detail) + ",\"drive\":" + MiniJson.Q(result2.Drive) + "}");
				break;
			}
			case "/api/unmount":
			{
				string s = MountManager.UnmountAll();
				ctx.Ui.InvokeIfRequired(delegate
				{
					ctx.Ui.RefreshState();
				});
				Reply(ctx, "{\"ok\":true,\"message\":" + MiniJson.Q(s) + "}");
				break;
			}
			case "/api/autostart":
			{
				object value2;
				bool flag = dictionary2.TryGetValue("enabled", out value2) && value2 is bool && (bool)value2;
				string err;
				bool flag2 = Autostart.Set(flag, out err);
				if (flag2)
				{
					ctx.Cfg.Autostart = flag;
					ctx.Cfg.Save();
				}
				Reply(ctx, "{\"ok\":" + (flag2 ? "true" : "false") + ",\"error\":" + MiniJson.Q(err) + "}");
				break;
			}
			case "/api/mkdir":
			{
				if (!ctx.Cfg.AllowWrite)
				{
					Reply(ctx, "{\"error\":\"共享为只读模式\",\"ok\":false}");
					break;
				}
				object value4;
				string text17 = (dictionary2.TryGetValue("path", out value4) ? (value4 as string) : null);
				string text18 = ((text17 == null) ? null : Dav.Map(ctx.Cfg, text17));
				if (text18 == null || text18 == "")
				{
					Reply(ctx, "{\"error\":\"路径无效\",\"ok\":false}");
					break;
				}
				if (!FileActions.AllowedPath(ctx, text18) || !FileActions.Can(ctx.Cfg, text18, 1))
				{
					Reply(ctx, "{}");
					break;
				}
				try
				{
					Directory.CreateDirectory(text18);
					Reply(ctx, "{\"ok\":true}");
					break;
				}
				catch (Exception ex5)
				{
					Reply(ctx, "{\"error\":" + MiniJson.Q(ex5.Message) + ",\"ok\":false}");
					break;
				}
			}
			case "/api/delete":
			{
				if (!ctx.Cfg.AllowWrite)
				{
					Reply(ctx, "{\"error\":\"共享为只读模式\",\"ok\":false}");
					break;
				}
				object value3;
				string text16 = (dictionary2.TryGetValue("path", out value3) ? (value3 as string) : null);
				string full = ((text16 == null) ? null : Dav.Map(ctx.Cfg, text16));
				if (full == null || full == "")
				{
					Reply(ctx, "{\"error\":\"路径无效\",\"ok\":false}");
					break;
				}
				try
				{
					if (!FileActions.AllowedPath(ctx, full, true) || !FileActions.Can(ctx.Cfg, full, 2) || Dav.RootMap(ctx.Cfg).Values.Any((string x) => Path.GetFullPath(x).TrimEnd('\\').Equals(Path.GetFullPath(full).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)))
					{
						ctx.Cfg.Visitors.Reject(ctx, 403, "禁止删除");
						break;
					}
					bool flag3 = Directory.Exists(full);
					if (!flag3 && !File.Exists(full))
					{
						throw new IOException("文件不存在");
					}
					HostDelete.Remove(full, flag3);
					ctx.Cfg.Visitors.Deleted(ctx, full, flag3);
					Reply(ctx, "{\"ok\":true}");
					break;
				}
				catch (Exception ex4)
				{
					Reply(ctx, "{\"error\":" + MiniJson.Q(ex4.Message) + ",\"ok\":false}");
					break;
				}
			}
			case "/api/upload":
			{
				if (!ctx.Cfg.AllowWrite)
				{
					Reply(ctx, "{\"error\":\"共享为只读模式\",\"ok\":false}");
					break;
				}
				if (Dav.RootList(ctx.Cfg).Count == 0)
				{
					Reply(ctx, "{\"error\":\"未设置共享文件夹\",\"ok\":false}");
					break;
				}
				string text2 = ctx.Req.Header("Content-Type", "");
				int num4 = text2.IndexOf("boundary=", StringComparison.OrdinalIgnoreCase);
				if (num4 < 0)
				{
					Reply(ctx, "{\"error\":\"需要 multipart 表单\",\"ok\":false}");
					break;
				}
				string text3 = text2.Substring(num4 + 9).Trim().Trim('"');
				string text4 = "";
				string text5 = "";
				long num5 = 0L;
				string text6 = "";
				try
				{
					using (BoundaryReader boundaryReader = new BoundaryReader(ctx.Req.BodyStream, text3, ctx.Req.BodyLen))
					{
						string text7;
						while ((text7 = boundaryReader.ReadLine()) != null && !(text7 == "--" + text3))
						{
							if (text7 == "--" + text3 + "--")
							{
								text7 = null;
								break;
							}
						}
						if (text7 != null)
						{
							string text15;
							do
							{
								IL_1073:
								string disp = "";
								while ((text7 = boundaryReader.ReadLine()) != null && !(text7 == ""))
								{
									int num6 = text7.IndexOf(':');
									if (num6 > 0)
									{
										string text8 = text7.Substring(0, num6).Trim().ToLowerInvariant();
										string text9 = text7.Substring(num6 + 1).Trim();
										if (text8 == "content-disposition")
										{
											disp = text9;
										}
										bool flag5 = text8 == "content-type";
									}
								}
								if (text7 == null)
								{
									break;
								}
								string dispParam = GetDispParam(disp, "name");
								string text10 = GetDispParam(disp, "filename");
								if (dispParam == "path")
								{
									MemoryStream memoryStream = new MemoryStream();
									boundaryReader.CopyData(memoryStream);
									text4 = Encoding.UTF8.GetString(memoryStream.ToArray()).Trim().Trim('/');
								}
								else if (!string.IsNullOrEmpty(text10))
								{
									int num7 = text10.LastIndexOfAny(new char[2] { '/', '\\' });
									if (num7 >= 0)
									{
										text10 = text10.Substring(num7 + 1);
									}
									switch (text10)
									{
									case "":
									case ".":
									case "..":
										boundaryReader.CopyData(Stream.Null);
										goto IL_1073;
									}
									string text11 = ((text4 == "") ? Dav.FirstShareName(ctx.Cfg) : text4);
									string text12 = Uri.UnescapeDataString(ctx.Req.Header("X-Upload-Folder", ""));
									if (text12.Length > 0)
									{
										string[] array2 = text12.Split('/');
										foreach (string text13 in array2)
										{
											if (text13.Trim().Length == 0 || text13.EndsWith(".") || text13.EndsWith(" ") || text13.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
											{
												throw new IOException("目录名无效");
											}
											text11 = text11 + "/" + text13;
										}
									}
									string text14 = Dav.Map(ctx.Cfg, ((text11 == "") ? "" : (text11 + "/")) + text10);
									if (!FileActions.AllowedPath(ctx, text14) || !FileActions.Can(ctx.Cfg, text14, (!File.Exists(text14)) ? 1 : 3))
									{
										throw new IOException("无上传权限");
									}
									if (text14 == null)
									{
										boundaryReader.CopyData(Stream.Null);
										goto IL_1073;
									}
									string directoryName = Path.GetDirectoryName(text14);
									if (!Directory.Exists(directoryName))
									{
										Directory.CreateDirectory(directoryName);
									}
									using (FileStream dst = new FileStream(text14, (!FileActions.Can(ctx.Cfg, text14, 2) || text12.Length > 0 || ctx.Req.Header("X-QuickShare-Drop", "") == "1") ? FileMode.CreateNew : FileMode.Create, FileAccess.Write, FileShare.None))
									{
										boundaryReader.CopyData(dst);
									}
									text5 = text10;
									num5 = new FileInfo(text14).Length;
									ctx.Cfg.Visitors.Change(ctx, "上传写入", text14);
								}
								else
								{
									boundaryReader.CopyData(Stream.Null);
								}
								text15 = boundaryReader.ReadLine();
							}
							while (text15 != null && !(text15 == "--"));
						}
						boundaryReader.Drain();
					}
				}
				catch (Exception ex3)
				{
					text6 = ex3.Message;
				}
				if (text6 != "")
				{
					Reply(ctx, "{\"error\":" + MiniJson.Q(text6) + ",\"ok\":false}");
					break;
				}
				if (text5 == "")
				{
					Reply(ctx, "{\"error\":\"没有收到文件\",\"ok\":false}");
					break;
				}
				Reply(ctx, "{\"ok\":true,\"name\":" + MiniJson.Q(text5) + ",\"size\":" + num5 + "}");
				break;
			}
			case "/api/quit":
				Reply(ctx, "{\"ok\":true}");
				ctx.Ui.InvokeIfRequired(delegate
				{
					ctx.Ui.BeginInvoke((Action)delegate
					{
						ctx.Ui.QuitFromApi();
					});
				});
				break;
			default:
				ctx.Resp.Code = 404;
				ctx.Resp.Status = "Not Found";
				ctx.Resp.Body = Encoding.UTF8.GetBytes("{\"error\":\"no such api\"}");
				ctx.Resp.Headers.Add(new KeyValuePair<string, string>("Content-Type", "application/json; charset=utf-8"));
				break;
			}
		}

		[StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
  struct NetResource269 { public int scope,type,display,usage;public string local,remote,comment,provider; }
  [DllImport("mpr.dll",CharSet=CharSet.Unicode)]
  static extern int WNetAddConnection2W(ref NetResource269 resource,string password,string username,int flags);
  internal static string Remote269(string port,string path,bool secure=true){
   int n;if(!int.TryParse(port,out n)||n<1||n>65535||String.IsNullOrEmpty(path)||path.Split('/').Any(x=>x==""||x=="."||x==".."||x.IndexOfAny(Path.GetInvalidFileNameChars())>=0))throw new IOException("无效目录");
   return @"\\127.0.0.1"+(secure?"@SSL@":"@")+n+@"\DavWWWRoot\mnt\"+path.Replace('/','\\');
  }
  internal static int Connect269(string drive,string port,string path,bool secure=true){
   if(drive==null||!Regex.IsMatch(drive,@"^[D-Z]:\z"))throw new IOException("请选择 D 至 Z 盘");
   if(Environment.GetLogicalDrives().Any(x=>x.StartsWith(drive,StringComparison.OrdinalIgnoreCase)))throw new IOException("盘符已占用，请更换");
   var resource=new NetResource269{type=1,local=drive,remote=Remote269(port,path,secure)};
   return WNetAddConnection2W(ref resource,null,null,0);
  }
  private static void Reply(HttpCtx ctx, string json)
		{
			ctx.Resp.Headers.Add(new KeyValuePair<string, string>("X-Icon-Version", Branding.Version));
			ctx.Resp.Headers.Add(new KeyValuePair<string, string>("Content-Type", "application/json; charset=utf-8"));
			ctx.Resp.Body = Encoding.UTF8.GetBytes(json);
		}

		private static string GetDispParam(string disp, string key)
		{
			if (string.IsNullOrEmpty(disp))
			{
				return "";
			}
			string[] array = disp.Split(';');
			foreach (string text in array)
			{
				string text2 = text.Trim();
				int num = text2.IndexOf('=');
				if (num <= 0)
				{
					continue;
				}
				string text3 = text2.Substring(0, num).Trim().ToLowerInvariant();
				if (text3 == key)
				{
					string text4 = text2.Substring(num + 1).Trim().Trim('"');
					if (text4 != "")
					{
						return text4;
					}
				}
				if (text3 == key + "*")
				{
					string text5 = text2.Substring(num + 1).Trim().Trim('"');
					int num2 = text5.IndexOf("''");
					if (num2 >= 0)
					{
						text5 = text5.Substring(num2 + 2);
					}
					try
					{
						return Uri.UnescapeDataString(text5);
					}
					catch
					{
						return text5;
					}
				}
			}
			return "";
		}
	}
	internal class BoundaryReader : IDisposable
	{
		private const int Chunk = 32768;

		private Stream _s;

		private long _left;

		private byte[] _needle;

		private int[] _fail;

		private int _state;

		private byte[] _pend;

		private int _pendCount;

		private byte[] _buf;

		private int _pos;

		private int _len;

		private byte[] _out;

		public long Remaining
		{
			get
			{
				return _left + (_len - _pos);
			}
		}

		public BoundaryReader(Stream s, string boundary, long total)
		{
			_s = s;
			_left = total;
			_needle = Encoding.ASCII.GetBytes("\r\n--" + boundary);
			_fail = new int[_needle.Length];
			int num = 0;
			for (int i = 1; i < _needle.Length; i++)
			{
				while (num > 0 && _needle[i] != _needle[num])
				{
					num = _fail[num - 1];
				}
				if (_needle[i] == _needle[num])
				{
					num++;
				}
				_fail[i] = num;
			}
			_state = 0;
			_pend = new byte[_needle.Length];
			_buf = new byte[32768];
			_out = new byte[32768];
			_pos = 0;
			_len = 0;
		}

		private bool Fill()
		{
			if (_left <= 0)
			{
				return false;
			}
			int count = (int)Math.Min(_buf.Length, _left);
			int num = _s.Read(_buf, 0, count);
			if (num <= 0)
			{
				return false;
			}
			_left -= num;
			_pos = 0;
			_len = num;
			return true;
		}

		private int ReadRaw()
		{
			if (_pos >= _len && !Fill())
			{
				return -1;
			}
			return _buf[_pos++];
		}

		public string ReadLine()
		{
			MemoryStream memoryStream = new MemoryStream(64);
			while (true)
			{
				int num = ReadRaw();
				if (num < 0)
				{
					break;
				}
				switch (num)
				{
				case 13:
					continue;
				case 10:
					return Encoding.UTF8.GetString(memoryStream.ToArray());
				}
				memoryStream.WriteByte((byte)num);
			}
			if (memoryStream.Length <= 0)
			{
				return null;
			}
			return Encoding.UTF8.GetString(memoryStream.ToArray());
		}

		public void Drain()
		{
			_pos = (_len = 0);
			byte[] array = new byte[65536];
			while (_left > 0)
			{
				int count = (int)Math.Min(array.Length, _left);
				int num = _s.Read(array, 0, count);
				if (num <= 0)
				{
					break;
				}
				_left -= num;
			}
		}

		public bool CopyData(Stream dst)
		{
			_state = 0;
			_pendCount = 0;
			int num = 0;
			while (_pos < _len || Fill())
			{
				byte b = _buf[_pos++];
				while (true)
				{
					if (b == _needle[_state])
					{
						_pend[_pendCount++] = b;
						_state++;
						if (_state != _needle.Length)
						{
							break;
						}
						_state = 0;
						_pendCount = 0;
						if (num > 0)
						{
							dst.Write(_out, 0, num);
						}
						return true;
					}
					if (_state == 0)
					{
						_out[num++] = b;
						if (num == _out.Length)
						{
							dst.Write(_out, 0, num);
							num = 0;
						}
						break;
					}
					int state = _state;
					_state = _fail[_state - 1];
					int num2 = state - _state;
					for (int i = 0; i < num2; i++)
					{
						_out[num++] = _pend[i];
						if (num == _out.Length)
						{
							dst.Write(_out, 0, num);
							num = 0;
						}
					}
					if (_state > 0)
					{
						for (int j = 0; j < _state; j++)
						{
							_pend[j] = _pend[num2 + j];
						}
						_pendCount = _state;
					}
					else
					{
						_pendCount = 0;
					}
				}
			}
			if (num > 0)
			{
				dst.Write(_out, 0, num);
			}
			return false;
		}

		public void Dispose()
		{
		}
	}
	internal static class Pages
	{
		private const string Css = "\n*{box-sizing:border-box;margin:0;padding:0}\nbody{font-family:'Segoe UI','Microsoft YaHei UI',-apple-system,sans-serif;color:#e9edf7;min-height:100vh;padding:26px;background:radial-gradient(1100px 620px at 10% -8%,rgba(59,108,246,.30),transparent 55%),radial-gradient(950px 700px at 96% 108%,rgba(139,92,246,.24),transparent 58%),radial-gradient(760px 520px at 70% 30%,rgba(52,150,246,.14),transparent 55%),linear-gradient(160deg,#141b2e,#101623);background-attachment:fixed}\n.wrap{max-width:760px;margin:0 auto}\n.card{background:rgba(27,34,52,.66);backdrop-filter:blur(18px) saturate(150%);-webkit-backdrop-filter:blur(18px) saturate(150%);border:1px solid rgba(110,130,190,.28);border-radius:16px;padding:20px 22px;margin-bottom:16px;box-shadow:0 8px 24px rgba(0,0,0,.30)}\nh1{font-size:22px;font-weight:700;letter-spacing:.5px}\n.sub{color:#8b94ab;font-size:12px;margin-top:4px}\n.row{display:flex;align-items:center;gap:12px}\n.spread{justify-content:space-between}\n.dot{width:10px;height:10px;border-radius:50%;background:#5b6478;flex:none}\n.dot.on{background:#34d199;box-shadow:0 0 0 4px rgba(52,209,153,.15)}\n.pill{background:#3b6cf6;color:#fff;border:0;border-radius:10px;padding:10px 18px;font-size:14px;font-weight:600;cursor:pointer}\n.pill:hover{background:#4f7dff}\n.pill.gray{background:#242e48;color:#c9d2ea}\n.pill.gray:hover{background:#2e3a5c}\n.pill.danger{background:#3a2534;color:#ff9db1}\n.path{background:rgba(18,24,40,.65);backdrop-filter:blur(8px);border:1px solid rgba(110,130,190,.25);border-radius:10px;padding:10px 14px;font-size:13px;color:#c9d2ea;flex:1;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}\ninput{background:rgba(18,24,40,.65);border:1px solid rgba(110,130,190,.25);border-radius:10px;padding:10px 14px;font-size:13px;color:#e9edf7;outline:none;width:220px}\ninput:focus{border-color:#3b6cf6}\n.dev{display:flex;align-items:center;gap:12px;padding:12px 14px;border-radius:12px;background:rgba(20,26,44,.60);backdrop-filter:blur(10px);-webkit-backdrop-filter:blur(10px);margin-bottom:8px}\n.dev:hover{background:#1e2740}\n.dev .info{flex:1}\n.dev .nm{font-size:14px;font-weight:600}\n.dev .meta{font-size:12px;color:#8b94ab;margin-top:2px}\n.badge{font-size:11px;padding:3px 8px;border-radius:999px;background:#242e48;color:#c9d2ea}\n.off{opacity:.55}\ntable{width:100%;border-collapse:collapse;font-size:13px}\nth{color:#8b94ab;text-align:left;font-weight:600;font-size:12px;padding:8px 10px;border-bottom:1px solid #2a3550}\ntd{padding:9px 10px;border-bottom:1px solid #232c44}\ntd a{color:#e9edf7;text-decoration:none}\ntd a:hover{color:#4f7dff}\n.crumb a{color:#8b94ab;text-decoration:none}.crumb a:hover{color:#4f7dff}\n.toast{position:fixed;left:50%;transform:translateX(-50%);bottom:26px;background:#242e48;border:1px solid #2a3550;color:#e9edf7;padding:10px 20px;border-radius:12px;font-size:13px;opacity:0;transition:.25s;pointer-events:none;z-index:9}\n.toast.show{opacity:1}\n.del{background:none;border:0;color:#ff9db1;cursor:pointer;font-size:12px;padding:4px 8px;border-radius:8px}\n.del:hover{background:#3a2534}\n.switch{position:relative;display:inline-block;width:46px;height:24px;flex:none}\n.switch input{display:none}\n.slider{position:absolute;inset:0;background:#2a3550;border-radius:999px;transition:.2s;cursor:pointer}\n.slider:before{content:'';position:absolute;width:18px;height:18px;border-radius:50%;background:#c9d2ea;top:3px;left:3px;transition:.2s}\n.switch input:checked + .slider{background:#3b6cf6}\n.switch input:checked + .slider:before{transform:translateX(22px);background:#fff}\n.lbl{font-size:13px;color:#c9d2ea}\n.sh{display:flex;align-items:center;gap:12px;padding:14px;border-radius:12px;background:rgba(20,26,44,.60);border:1px solid rgba(110,130,190,.16);margin-bottom:10px;text-decoration:none;color:#e9edf7}.sh:last-child{margin-bottom:0}.sh:hover{background:#1e2740;border-color:rgba(110,130,190,.36)}.sh .ic{width:34px;height:34px;border-radius:10px;flex:none;display:flex;align-items:center;justify-content:center;background:linear-gradient(135deg,#3B6CF6,#7C9BFF)}.sh .nm{font-size:14px;font-weight:600;flex:1;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}.sh .pt{font-size:12px;color:#8b94ab;max-width:45%;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}.sh .go{color:#8b94ab;font-size:18px;line-height:1}\n@media (max-width:640px){\nhtml,body{max-width:100%;overflow-x:clip}\n*{min-width:0}\n.wrap{width:100%;max-width:100%}\nbody{padding:14px 10px}\n.card{padding:14px 14px;border-radius:16px;margin-bottom:12px;max-width:100%}\nh1{font-size:19px}\n.row{flex-wrap:wrap;gap:10px;max-width:100%}\n.row>*{max-width:100%}\n.spread{flex-wrap:wrap}\n.spread>.row{width:100%;justify-content:flex-start}\n.row .path{flex:1 1 100%;order:-1}\ninput#mip{flex:1 1 100%;width:100%}\ninput[type=file]{display:none!important}\n.pill{white-space:nowrap;flex:none}\n.dev{flex-wrap:wrap}\n.dev .info{flex:1 1 55%}\ntable{display:block;width:100%}\ntable tbody{display:block;width:100%}\ntable tr{display:block;position:relative;background:rgba(18,24,40,.55);border:1px solid rgba(110,130,190,.22);border-radius:12px;margin-bottom:8px;padding:12px 14px}\ntable th{display:none}\ntable tr.hd{display:none}\ntable td{display:inline;border:0;padding:0;font-size:12px;color:#8b94ab;word-break:break-all}\ntable td:first-child{display:block;font-size:15px;font-weight:600;color:#e9edf7;margin-bottom:5px;padding-right:46px}\ntable td[data-l]:before{content:attr(data-l) \" \"}\ntable td[data-l]+td[data-l]:before{content:\"· \" attr(data-l) \" \"}\ntable td.op{position:absolute;right:8px;top:6px;padding:0;display:block}\n.toast{bottom:auto;top:14px;left:12px;right:12px;width:auto;transform:none;text-align:center}\n}\n";

		public static void ProtectDownload(HttpCtx ctx, string path)
		{
			string text = Path.GetExtension(path).ToLowerInvariant();
			if (text == ".html" || text == ".svg")
			{
				ctx.Resp.Headers.Add(new KeyValuePair<string, string>("Content-Security-Policy", "sandbox; script-src 'none'; object-src 'none'"));
			}
			ctx.Resp.Headers.Add(new KeyValuePair<string, string>("X-Content-Type-Options", "nosniff"));
		}

		public static string MimeOf(string path)
		{
			switch (Path.GetExtension(path).ToLowerInvariant())
			{
			case ".mp4":
				return "video/mp4";
			case ".mov":
				return "video/quicktime";
			case ".avi":
				return "video/x-msvideo";
			case ".mkv":
				return "video/x-matroska";
			case ".webm":
				return "video/webm";
			case ".mp3":
				return "audio/mpeg";
			case ".wav":
				return "audio/wav";
			case ".m4a":
				return "audio/mp4";
			case ".flac":
				return "audio/flac";
			case ".ogg":
			case ".opus":
				return "audio/ogg";
			case ".avif":
				return "image/avif";
			case ".bmp":
				return "image/bmp";
			case ".m4v":
				return "video/mp4";
			case ".aac":
				return "audio/aac";
			case ".png":
				return "image/png";
			case ".jpg":
			case ".jpeg":
				return "image/jpeg";
			case ".gif":
				return "image/gif";
			case ".webp":
				return "image/webp";
			case ".svg":
				return "image/svg+xml";
			case ".pdf":
				return "application/pdf";
			case ".txt":
				return "text/plain; charset=utf-8";
			case ".html":
				return "text/html; charset=utf-8";
			case ".json":
				return "application/json";
			case ".zip":
				return "application/zip";
			case ".doc":
			case ".docx":
				return "application/msword";
			case ".xls":
			case ".xlsx":
				return "application/vnd.ms-excel";
			case ".ppt":
			case ".pptx":
				return "application/vnd.ms-powerpoint";
			default:
				return "application/octet-stream";
			}
		}

		public static string HumanSize(long n)
		{
			if (n < 1024)
			{
				return n + " B";
			}
			if (n < 1048576)
			{
				return ((double)n / 1024.0).ToString("F1") + " KB";
			}
			if (n < 1073741824)
			{
				return ((double)n / 1048576.0).ToString("F1") + " MB";
			}
			if (n >= 1099511627776L)
			{
				return ((double)n / 1099511627776.0).ToString("0.##") + " TB";
			}
			return ((double)n / 1073741824.0).ToString("0.##") + " GB";
		}

		private static string TransferCss()
		{
			return ".dlbar{position:fixed;left:50%;transform:translateX(-50%);bottom:18px;width:min(520px,calc(100% - 24px));background:rgba(22,29,47,.97);border:1px solid rgba(110,130,190,.38);border-radius:14px;padding:12px 14px;display:none;z-index:99;box-shadow:0 12px 32px rgba(0,0,0,.5);box-sizing:border-box}\n.dlbar.show{display:block}\n.dlbar .t{display:flex;justify-content:space-between;align-items:center;gap:10px;font-size:13px;color:#e9edf7;margin-bottom:9px}\n.dlbar .t .nm{overflow:hidden;text-overflow:ellipsis;white-space:nowrap}\n.dlbar .t em{font-style:normal;color:#9aa3b8;font-size:12px;flex:none;white-space:nowrap}\n.dlbar .bar{height:8px;border-radius:6px;background:rgba(255,255,255,.10);overflow:hidden}\n.dlbar .bar i{display:block;height:100%;width:0;border-radius:6px;background:linear-gradient(90deg,#3B6CF6,#7C9BFF);transition:width .12s linear}\n.dlbar.done .bar i{background:linear-gradient(90deg,#2FBF8A,#34D199)}\n.dlbar.err .bar i{background:linear-gradient(90deg,#D64254,#FF7A8A)}\n@media(max-width:640px){.dlbar{bottom:10px;padding:10px 12px}.dlbar .t{flex-direction:column;align-items:flex-start;gap:3px}.dlbar .t em{font-size:11px}.dlbar .t .nm{white-space:normal;line-height:1.35}}";
		}

		private static string TransferJs()
		{
			return "var _tr={box:null,t0:0,lt:0,lb:0,sp:0,h:0};\nfunction _fmt(b){if(!isFinite(b)||b<0)return '—';if(b<1024)return b.toFixed(0)+' B';if(b<1048576)return (b/1024).toFixed(1)+' KB';if(b<1073741824)return (b/1048576).toFixed(1)+' MB';return (b/1073741824).toFixed(2)+' GB'}\nfunction _spd(v){if(!isFinite(v)||v<=0)return '—';if(v<1048576)return (v/1024).toFixed(0)+' KB/s';return (v/1048576).toFixed(1)+' MB/s'}\nfunction _trInit(){\n  if(_tr.box)return;\n  var box=document.createElement('div');box.className='dlbar';\n  var row=document.createElement('div');row.className='t';\n  var nm=document.createElement('span');nm.className='nm';nm.id='trNm';nm.textContent='传输中';\n  var info=document.createElement('em');info.id='trInfo';info.textContent='';\n  row.appendChild(nm);row.appendChild(info);\n  var bar=document.createElement('div');bar.className='bar';\n  var fill=document.createElement('i');fill.id='trBar';bar.appendChild(fill);\n  box.appendChild(row);box.appendChild(bar);\n  document.body.appendChild(box);\n  _tr.box=box;\n}\nfunction _trStart(nm){\n  _trInit();clearTimeout(_tr.h);\n  _tr.box.className='dlbar show';\n  document.getElementById('trNm').textContent=nm;\n  document.getElementById('trBar').style.width='0%';\n  document.getElementById('trInfo').textContent='0%';\n  _tr.t0=Date.now();_tr.lt=Date.now();_tr.lb=0;_tr.sp=0;\n}\nfunction _trStep(loaded,total){\n  if(!_tr.box)return;\n  var p=total>0?Math.min(100,loaded*100/total):0;\n  document.getElementById('trBar').style.width=p.toFixed(1)+'%';\n  var now=Date.now();\n  _tr.tl=loaded;\n  if(now-_tr.lt>=350){\n    var inst=(loaded-_tr.lb)*1000/(now-_tr.lt);\n    _tr.sp=_tr.sp>0?(_tr.sp*0.55+inst*0.45):inst;\n    _tr.lt=now;_tr.lb=loaded;\n  }\n  if(_tr.sp<=0){\n    var el=(now-_tr.t0)/1000;\n    if(el>0.05)_tr.sp=loaded/el;\n  }\n  var s=p.toFixed(0)+'% · '+_spd(_tr.sp);\n  if(total>0)s=s+' · '+_fmt(loaded)+' / '+_fmt(total);\n  document.getElementById('trInfo').textContent=s;\n}\nfunction _trDone(msg){\n  if(!_tr.box)return;\n  var sec=(Date.now()-_tr.t0)/1000;\n  if(sec<0.1)sec=0.1;\n  var avg=(sec>0.5&&_tr.tl>0)?_tr.tl/sec:0;\n  document.getElementById('trBar').style.width='100%';\n  _tr.box.className='dlbar show done';\n  document.getElementById('trInfo').textContent=(msg?msg:'完成')+(avg>0?(' · 平均 '+_spd(avg)):'');\n  clearTimeout(_tr.h);\n  _tr.h=setTimeout(function(){_tr.box.className='dlbar'},4000);\n}\nfunction _trErr(msg){\n  if(!_tr.box)return;\n  _tr.box.className='dlbar show err';\n  document.getElementById('trInfo').textContent=msg?msg:'传输失败';\n  clearTimeout(_tr.h);\n  _tr.h=setTimeout(function(){_tr.box.className='dlbar'},4200);\n}\nfunction _upOne(f,rel){\n  return new Promise(function(res,rej){\n    var fd=new FormData();\n    fd.append('path',rel);\n    fd.append('file',f,f.name);\n    var x=new XMLHttpRequest();\n    x.open('POST','/api/upload');    if(f.xjDrop)x.setRequestHeader('X-QuickShare-Drop','1');var rp=f.xjPath||f.webkitRelativePath||'';\n    if(rp){var sub=rp.substring(0,rp.lastIndexOf('/'));if(!sub)return rej(new Error('浏览器没有提供目录结构'));x.setRequestHeader('X-Upload-Folder',encodeURIComponent(sub));}\n    x.upload.onprogress=function(e){if(e.lengthComputable)_trStep(e.loaded,e.total)};\n    x.onload=function(){\n      try{\n        var r=JSON.parse(x.responseText);\n        if(r&&r.ok)res(r);\n        else rej(new Error((r&&r.error)?r.error:'上传失败'));\n      }catch(err){rej(new Error('响应异常'))}\n    };\n    x.onerror=function(){rej(new Error('网络中断'))};\n    x.onabort=function(){rej(new Error('已取消'))};\n    x.send(fd);\n  });\n}\nfunction _upQueue(files,rel,done){\n  var arr=[];for(var i=0;i<files.length;i++)arr.push(files[i]);\n  if(!arr.length)return;\n  var idx=0,ok=0;\n  function next(){\n    if(idx>=arr.length){\n      _trDone('全部完成 · '+ok+' / '+arr.length+' 个文件');\n      if(done)done(ok);\n      return;\n    }\n    var f=arr[idx];\n    _trStart((arr.length>1?'('+(idx+1)+'/'+arr.length+') ':'')+'上传 '+(f.webkitRelativePath||f.name));\n    _upOne(f,rel).then(function(){ok++;idx++;next()}).catch(function(e){_trErr('已完成 '+ok+'/'+arr.length+'，失败：'+(f.webkitRelativePath||f.name)+' '+e.message);if(done)done(0)});\n  }\n  next();\n}\nfunction _dlSave(blob,name){\n  var u=URL.createObjectURL(blob);\n  var a=document.createElement('a');\n  a.href=u;a.download=name;\n  document.body.appendChild(a);a.click();a.remove();\n  setTimeout(function(){URL.revokeObjectURL(u)},8000);\n}\nfunction _dl(href,name){\n  _trStart('下载 '+name);\n  fetch(href).then(function(resp){\n    if(!resp.ok)throw new Error('HTTP '+resp.status);\n    var total=parseInt(resp.headers.get('Content-Length')||'0',10);\n    if(!resp.body||!total||total>209715200){\n      try{if(resp.body)resp.body.cancel()}catch(e){}\n      _trDone('已交给浏览器下载');\n      var link=document.createElement('a');link.href=href;link.download=name;document.body.append(link);link.click();link.remove();\n      return null;\n    }\n    var reader=resp.body.getReader();\n    var chunks=[];var loaded=0;\n    function pump(){\n      return reader.read().then(function(r){\n        if(r.done){\n          var blob=new Blob(chunks,{type:resp.headers.get('Content-Type')||'application/octet-stream'});\n          _dlSave(blob,name);\n          _trDone('下载完成 · '+_fmt(loaded));\n          return;\n        }\n        chunks.push(r.value);\n        loaded+=r.value.length;\n        _trStep(loaded,total);\n        return pump();\n      });\n    }\n    return pump();\n  }).catch(function(e){_trErr('下载失败：'+e.message)});\n}\nfunction _dlBind(){\n  var as=document.querySelectorAll('table a[href]');\n  for(var i=0;i<as.length;i++){\n    (function(a){\n      var h=a.getAttribute('href');\n      if(!h||h.charAt(h.length-1)==='/')return;\n      a.addEventListener('click',function(ev){ev.preventDefault();_dl(h,(a.dataset.filename||a.textContent.trim()))});\n    })(as[i]);\n  }\n}\n// 覆盖页面里原有的上传函数：改走带进度条的队列（多文件串行）\nfunction upload(inp){\n  var fs=inp.files;\n  if(!fs||!fs.length)return;\n  _upQueue(fs,'',function(ok){\n    inp.value='';\n    if(ok>0){\n      if(typeof refresh==='function'){try{refresh()}catch(e){}}\n      if(location.pathname.indexOf('/files')===0){setTimeout(function(){location.reload()},1000)}\n    }\n  });\n}\nfunction uploadTo(inp){\n  var fs=inp.files;\n  if(!fs||!fs.length)return;\n  var rel=decodeURIComponent(location.pathname).replace(/^\\/files\\/?/,'').replace(/\\/$/,'');\n  _upQueue(fs,rel,function(ok){\n    inp.value='';\n    if(ok>0)setTimeout(function(){location.reload()},1000);\n  });\n}";
		}

		public static string MainUI(HttpCtx ctx)
		{
			return "<!doctype html><html lang=\"zh-CN\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width,initial-scale=1\"><title>熙俊快传 · 局域网直连</title><style>\n*{box-sizing:border-box;margin:0;padding:0}\nbody{font-family:'Segoe UI','Microsoft YaHei UI',-apple-system,sans-serif;color:#e9edf7;min-height:100vh;padding:26px;background:radial-gradient(1100px 620px at 10% -8%,rgba(59,108,246,.30),transparent 55%),radial-gradient(950px 700px at 96% 108%,rgba(139,92,246,.24),transparent 58%),radial-gradient(760px 520px at 70% 30%,rgba(52,150,246,.14),transparent 55%),linear-gradient(160deg,#141b2e,#101623);background-attachment:fixed}\n.wrap{max-width:760px;margin:0 auto}\n.card{background:rgba(27,34,52,.66);backdrop-filter:blur(18px) saturate(150%);-webkit-backdrop-filter:blur(18px) saturate(150%);border:1px solid rgba(110,130,190,.28);border-radius:16px;padding:20px 22px;margin-bottom:16px;box-shadow:0 8px 24px rgba(0,0,0,.30)}\nh1{font-size:22px;font-weight:700;letter-spacing:.5px}\n.sub{color:#8b94ab;font-size:12px;margin-top:4px}\n.row{display:flex;align-items:center;gap:12px}\n.spread{justify-content:space-between}\n.dot{width:10px;height:10px;border-radius:50%;background:#5b6478;flex:none}\n.dot.on{background:#34d199;box-shadow:0 0 0 4px rgba(52,209,153,.15)}\n.pill{background:#3b6cf6;color:#fff;border:0;border-radius:10px;padding:10px 18px;font-size:14px;font-weight:600;cursor:pointer}\n.pill:hover{background:#4f7dff}\n.pill.gray{background:#242e48;color:#c9d2ea}\n.pill.gray:hover{background:#2e3a5c}\n.pill.danger{background:#3a2534;color:#ff9db1}\n.path{background:rgba(18,24,40,.65);backdrop-filter:blur(8px);border:1px solid rgba(110,130,190,.25);border-radius:10px;padding:10px 14px;font-size:13px;color:#c9d2ea;flex:1;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}\ninput{background:rgba(18,24,40,.65);border:1px solid rgba(110,130,190,.25);border-radius:10px;padding:10px 14px;font-size:13px;color:#e9edf7;outline:none;width:220px}\ninput:focus{border-color:#3b6cf6}\n.dev{display:flex;align-items:center;gap:12px;padding:12px 14px;border-radius:12px;background:rgba(20,26,44,.60);backdrop-filter:blur(10px);-webkit-backdrop-filter:blur(10px);margin-bottom:8px}\n.dev:hover{background:#1e2740}\n.dev .info{flex:1}\n.dev .nm{font-size:14px;font-weight:600}\n.dev .meta{font-size:12px;color:#8b94ab;margin-top:2px}\n.badge{font-size:11px;padding:3px 8px;border-radius:999px;background:#242e48;color:#c9d2ea}\n.off{opacity:.55}\ntable{width:100%;border-collapse:collapse;font-size:13px}\nth{color:#8b94ab;text-align:left;font-weight:600;font-size:12px;padding:8px 10px;border-bottom:1px solid #2a3550}\ntd{padding:9px 10px;border-bottom:1px solid #232c44}\ntd a{color:#e9edf7;text-decoration:none}\ntd a:hover{color:#4f7dff}\n.crumb a{color:#8b94ab;text-decoration:none}.crumb a:hover{color:#4f7dff}\n.toast{position:fixed;left:50%;transform:translateX(-50%);bottom:26px;background:#242e48;border:1px solid #2a3550;color:#e9edf7;padding:10px 20px;border-radius:12px;font-size:13px;opacity:0;transition:.25s;pointer-events:none;z-index:9}\n.toast.show{opacity:1}\n.del{background:none;border:0;color:#ff9db1;cursor:pointer;font-size:12px;padding:4px 8px;border-radius:8px}\n.del:hover{background:#3a2534}\n.switch{position:relative;display:inline-block;width:46px;height:24px;flex:none}\n.switch input{display:none}\n.slider{position:absolute;inset:0;background:#2a3550;border-radius:999px;transition:.2s;cursor:pointer}\n.slider:before{content:'';position:absolute;width:18px;height:18px;border-radius:50%;background:#c9d2ea;top:3px;left:3px;transition:.2s}\n.switch input:checked + .slider{background:#3b6cf6}\n.switch input:checked + .slider:before{transform:translateX(22px);background:#fff}\n.lbl{font-size:13px;color:#c9d2ea}\n.sh{display:flex;align-items:center;gap:12px;padding:14px;border-radius:12px;background:rgba(20,26,44,.60);border:1px solid rgba(110,130,190,.16);margin-bottom:10px;text-decoration:none;color:#e9edf7}.sh:last-child{margin-bottom:0}.sh:hover{background:#1e2740;border-color:rgba(110,130,190,.36)}.sh .ic{width:34px;height:34px;border-radius:10px;flex:none;display:flex;align-items:center;justify-content:center;background:linear-gradient(135deg,#3B6CF6,#7C9BFF)}.sh .nm{font-size:14px;font-weight:600;flex:1;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}.sh .pt{font-size:12px;color:#8b94ab;max-width:45%;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}.sh .go{color:#8b94ab;font-size:18px;line-height:1}\n@media (max-width:640px){\nhtml,body{max-width:100%;overflow-x:clip}\n*{min-width:0}\n.wrap{width:100%;max-width:100%}\nbody{padding:14px 10px}\n.card{padding:14px 14px;border-radius:16px;margin-bottom:12px;max-width:100%}\nh1{font-size:19px}\n.row{flex-wrap:wrap;gap:10px;max-width:100%}\n.row>*{max-width:100%}\n.spread{flex-wrap:wrap}\n.spread>.row{width:100%;justify-content:flex-start}\n.row .path{flex:1 1 100%;order:-1}\ninput#mip{flex:1 1 100%;width:100%}\ninput[type=file]{display:none!important}\n.pill{white-space:nowrap;flex:none}\n.dev{flex-wrap:wrap}\n.dev .info{flex:1 1 55%}\ntable{display:block;width:100%}\ntable tbody{display:block;width:100%}\ntable tr{display:block;position:relative;background:rgba(18,24,40,.55);border:1px solid rgba(110,130,190,.22);border-radius:12px;margin-bottom:8px;padding:12px 14px}\ntable th{display:none}\ntable tr.hd{display:none}\ntable td{display:inline;border:0;padding:0;font-size:12px;color:#8b94ab;word-break:break-all}\ntable td:first-child{display:block;font-size:15px;font-weight:600;color:#e9edf7;margin-bottom:5px;padding-right:46px}\ntable td[data-l]:before{content:attr(data-l) \" \"}\ntable td[data-l]+td[data-l]:before{content:\"· \" attr(data-l) \" \"}\ntable td.op{position:absolute;right:8px;top:6px;padding:0;display:block}\n.toast{bottom:auto;top:14px;left:12px;right:12px;width:auto;transform:none;text-align:center}\n}\n" + TransferCss() + "</style></head><body><div class=\"wrap\"><div class=\"card\"><div class=\"row spread\"><div><h1>熙俊快传</h1><div class=\"sub\">局域网直连 · 按共享设置访问</div></div><div class=\"row\"><span class=\"dot\" id=\"dot\"></span><span class=\"lbl\" id=\"st\">读取中…</span><button class=\"pill\" id=\"toggle\">启动共享</button></div></div></div><div class=\"card\"><div class=\"sub\" style=\"margin-bottom:8px\">共享文件夹</div><div class=\"row\"><div class=\"path\" id=\"share\">—</div><button class=\"pill gray\" onclick=\"document.getElementById('upfile').click()\">上传文件</button><button class='pill gray' onclick=\"this.nextElementSibling.click()\">上传文件夹</button><input type='file' hidden multiple webkitdirectory directory onchange=\"uploadTo(this)\"><input type=\"file\" id=\"upfile\" multiple style=\"display:none\" onchange=\"upload(this)\"></div></div><div class=\"card\"><div class=\"sub\" style=\"margin-bottom:8px\">共享链接</div><div class=\"row\"><div class=\"path\" id=\"addr\">—</div><button class=\"pill gray\" onclick=\"cp()\">复制链接</button></div></div><div class=\"card\"><div class=\"row spread\" style=\"margin-bottom:10px\"><div class=\"sub\">局域网中的设备</div><div class=\"row\"><input id=\"mip\" placeholder=\"IP:端口\" style=\"width:180px\"><button class=\"pill gray\" onclick=\"connect()\">连接</button></div></div><div id=\"devs\"></div><div class=\"row\" style=\"margin-top:14px;gap:10px\"><label class=\"row\" style=\"gap:8px\"><span class=\"switch\"><input type=\"checkbox\" id=\"autostart\" onchange=\"autostart(this)\"><span class=\"slider\"></span></span><span class=\"lbl\">开机自启并自动重连</span></label><label class=\"row\" style=\"gap:8px;margin-left:18px\"><span class=\"switch\"><input type=\"checkbox\" id=\"unmount\" onchange=\"unmountZ(this)\"><span class=\"slider\"></span></span><span class=\"lbl\">已挂载磁盘</span></label></div></div><div class=\"toast\" id=\"toast\"></div><script>\n" + Js() + TransferJs() + "\n</script></div>" + BrowserUI() + "</body></html>";
		}

		private static string Js()
		{
			return "function toast(m){const t=document.getElementById('toast');t.textContent=m;t.classList.add('show');clearTimeout(t._h);t._h=setTimeout(()=>t.classList.remove('show'),2200)}\nfunction cp(){navigator.clipboard.writeText(document.getElementById('addr').textContent);toast('已复制')}\nasync function refresh(){try{const r=await fetch('/api/state');if(window.quickIcon9)window.quickIcon9(r.headers.get('X-Icon-Version'));const s=await r.json();\ndocument.getElementById('dot').className='dot'+(s.running?' on':'');\ndocument.getElementById('st').textContent=s.running?'共享已开启':'共享已关闭';\nconst t=document.getElementById('toggle');t.textContent=s.running?'关闭共享':'启动共享';\nconst sl=(s.shares&&s.shares.length)?s.shares:[];\ndocument.getElementById('share').innerHTML=(sl.length?sl.map(x=>'<div class=\"path\" style=\"margin:4px 0\">'+esc(x)+'</div>').join(''):'<div class=\"path\">未设置（请在电脑端窗口里添加文件夹）</div>')+'<div class=\"sub\" style=\"margin-top:8px\">'+(s.allowWrite?'可读写 · 对方能上传和删除':'只读 · 对方只能下载')+' · '+(s.hasPassword?'需要密码访问':'免密码访问')+'</div>';\ndocument.getElementById('addr').textContent='https://'+s.ip+':'+s.port+'/files/';\ndocument.getElementById('autostart').checked=!!s.autostart;\ndocument.getElementById('unmount').checked=!!s.mounted;\ndocument.getElementById('unmount').disabled=!s.mounted;\nconst d=document.getElementById('devs');d.innerHTML='';\n(s.peers||[]).forEach(p=>{const el=document.createElement('div');el.className='dev'+(p.online?'':' off');\nel.innerHTML='<span class=\"dot'+(p.online?' on':'')+'\"></span><div class=\"info\"><div class=\"nm\">'+esc(p.name)+'</div><div class=\"meta\">'+esc(p.ip)+':'+p.port+' · '+esc(p.share||'未知共享')+(p.online?'':' · 离线')+'</div></div>'+(p.online?'<button class=\"pill\" onclick=\"mount(\\''+esc(p.ip)+'\\','+p.port+')\">挂载为磁盘</button>':'<span class=\"badge\">离线</span>');\nd.appendChild(el)});}catch(e){document.getElementById('st').textContent='连不上本机服务'}}\nfunction esc(s){return (s||'').replace(/[&<>]/g,function(c){return {'&':'&amp;','<':'&lt;','>':'&gt;'}[c]}).replace(/\\x27/g,'&#39;').replace(/\\x22/g,'&quot;')}\ndocument.getElementById('toggle').onclick=async()=>{const s=await(await fetch('/api/state')).json();const next=!s.running;const r=await(await fetch('/api/toggle',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({running:next})})).json();toast(next?'已启动共享':'已关闭共享');refresh()};\nasync function connect(){const v=document.getElementById('mip').value.trim();if(!v)return toast('请填 IP:端口');const a=v.split(':');const r=await(await fetch('/api/mount',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({ip:a[0],port:parseInt(a[1]||'8422')})})).json();toast(r.ok?(r.message||'已挂载'):((r.error||'挂载失败')+(r.detail?' · '+r.detail:'')));document.getElementById('mip').value='';refresh()}\nasync function mount(ip,port){toast('正在挂载 '+ip+' …');const r=await(await fetch('/api/mount',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({ip:ip,port:port})})).json();toast(r.ok?(r.message||'已挂载'):((r.error||'挂载失败')+(r.detail?' · '+r.detail:'')));refresh()}\nasync function autostart(el){const r=await(await fetch('/api/autostart',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({enabled:el.checked})})).json();if(!r.ok){el.checked=!el.checked;toast(r.error||'设置失败')}else toast(el.checked?'已设置开机自启+自动重连':'已关闭开机自启')}\nasync function unmountZ(el){if(!el.checked)return;const r=await(await fetch('/api/unmount',{method:'POST'})).json();toast(r.message||'已断开');refresh()}\nasync function upload(inp){const fs=inp.files;if(!fs.length)return;toast('上传中…共 '+fs.length+' 个');let ok=0;for(const f of fs){const fd=new FormData();fd.append('path','');fd.append('file',f,f.name);try{const r=await(await fetch('/api/upload',{method:'POST',body:fd})).json();if(r.ok)ok++;else{toast(r.error||'上传失败');break}}catch(e){toast('上传中断');break}}if(ok>0)toast('已上传 '+ok+' 个文件到共享文件夹');inp.value='';refresh()}\nrefresh();setInterval(refresh,2000);";
		}

		public static void ServeFiles(HttpCtx ctx)
		{
			string text = Uri.UnescapeDataString(ctx.Req.Path).Substring("/files".Length).TrimStart('/');
			bool desktopAdmin33 = VisitorGate.Admin(ctx);
			bool desktopShell30 = text == "" && desktopAdmin33 && ctx.Req.RawPath.Contains("ui=334");
			bool remoteClientPath33 = desktopAdmin33 && (text.StartsWith("r30w-", StringComparison.OrdinalIgnoreCase) || text.StartsWith("r30-", StringComparison.OrdinalIgnoreCase));
			bool noShare30 = Dav.RootList(ctx.Cfg).Count == 0;
			bool shareStopped30 = !ctx.Cfg.Running;
			if ((noShare30 || shareStopped30) && !desktopShell30 && !remoteClientPath33)
			{
				// UI23：本机桌面端可能停留在 /files/aa/ 等子路径，或硬跳转时丢失 ui 参数。
				// 此时不能返回纯文本 503，否则 SPA 无法启动，二选一引导也不会弹出。
				if (desktopAdmin33)
				{
					ctx.Resp.Headers.Add(new KeyValuePair<string, string>("Content-Type", "text/html; charset=utf-8"));
					ctx.Resp.Headers.Add(new KeyValuePair<string, string>("Cache-Control", "no-store"));
					ctx.Resp.Body = Encoding.UTF8.GetBytes(ShareRootPage(ctx));
					return;
				}
				ctx.Resp.Code = 503;
				ctx.Resp.Status = "Service Unavailable";
				ctx.Resp.Body = Encoding.UTF8.GetBytes("<meta charset='utf-8'>" + (noShare30 ? "共享未开启或未选择文件夹" : "共享已关闭"));
				return;
			}
			if (text == "")
			{
				ctx.Resp.Headers.Add(new KeyValuePair<string, string>("Content-Type", "text/html; charset=utf-8"));
				ctx.Resp.Headers.Add(new KeyValuePair<string, string>("Cache-Control", "no-store"));
				ctx.Resp.Body = Encoding.UTF8.GetBytes(ShareRootPage(ctx));
				return;
			}
			string text2 = Dav.Map(ctx.Cfg, text);
			if (text2 == null || text2 == "")
			{
				ctx.Resp.Code = 404;
				ctx.Resp.Status = "Not Found";
				ctx.Resp.Body = Encoding.UTF8.GetBytes("404 not found");
				return;
			}
			try
			{
				FileActions.Demand(ctx, text2);
			}
			catch (FileActions.Challenge)
			{
				throw;
			}
			catch
			{
				ctx.Cfg.Visitors.Reject(ctx, 403, "无法访问此路径");
				return;
			}
			if (Directory.Exists(text2))
			{
				ctx.Resp.Headers.Add(new KeyValuePair<string, string>("Content-Type", "text/html; charset=utf-8"));
				ctx.Resp.Headers.Add(new KeyValuePair<string, string>("Cache-Control", "no-store"));
				ctx.Resp.Body = Encoding.UTF8.GetBytes(DirPage(ctx, text, text2).Replace("</head>", "<meta name='qs-visit' content='" + ctx.Visit + "'></head>"));
				return;
			}
			if (!File.Exists(text2))
			{
				ctx.Resp.Code = 404;
				ctx.Resp.Status = "Not Found";
				ctx.Resp.Body = Encoding.UTF8.GetBytes("404 not found");
				return;
			}
			if(ctx.Req.RawPath.Contains("?play27=")){Media8.Play270(ctx,text2);return;}
   if (ctx.Req.RawPath.Contains("?thumb=1") || ctx.Req.RawPath.Contains("?compat=1"))
			{
				try
				{
					text2 = Media8.Get(text2, ctx.Req.RawPath.Contains("?thumb=1"));
				}
				catch (Exception)
				{
					ctx.Resp.Code = 415;
					ctx.Resp.Status = "Unsupported Media Type";
					return;
				}
			}
			FileStream fileStream = null;
			try
			{
				fileStream = new FileStream(text2, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
			}
			catch
			{
				ctx.Resp.Code = 403;
				ctx.Resp.Status = "Forbidden";
				return;
			}
			long length = fileStream.Length;
			ctx.Resp.Headers.Add(new KeyValuePair<string, string>("Accept-Ranges", "bytes"));
			if (ctx.Req.RawPath.EndsWith("?download=1"))
			{
				ctx.Resp.Headers.Add(new KeyValuePair<string, string>("Content-Disposition", "attachment; filename*=UTF-8''" + Uri.EscapeDataString(Path.GetFileName(text2))));
			}
			ProtectDownload(ctx, text2);
			ctx.Resp.Headers.Add(new KeyValuePair<string, string>("Content-Type", MimeOf(text2)));
			ctx.Resp.Headers.Add(new KeyValuePair<string, string>("Last-Modified", File.GetLastWriteTimeUtc(text2).ToString("r")));
			ctx.Resp.Headers.Add(new KeyValuePair<string, string>("ETag", "\"" + text2.GetHashCode().ToString("x8") + "-" + length.ToString("x") + "\""));
			string text3 = ctx.Req.Header("Range", "");
			if (text3.StartsWith("bytes=", StringComparison.OrdinalIgnoreCase))
			{
				string text4 = text3.Substring(6).Split(',')[0].Trim();
				long num = 0L;
				long num2 = length - 1;
				bool flag = false;
				if (text4.StartsWith("-"))
				{
					long result;
					if (long.TryParse(text4.Substring(1), out result))
					{
						num = Math.Max(0L, length - result);
						flag = true;
					}
				}
				else
				{
					string[] array = text4.Split('-');
					long result2;
					if (long.TryParse(array[0], out result2))
					{
						num = result2;
						long result3;
						if (array.Length > 1 && long.TryParse(array[1], out result3))
						{
							num2 = Math.Min(result3, length - 1);
						}
						flag = num < length;
					}
				}
				if (flag && num <= num2)
				{
					ctx.Resp.Code = 206;
					ctx.Resp.Status = "Partial Content";
					ctx.Resp.Headers.Add(new KeyValuePair<string, string>("Content-Range", "bytes " + num + "-" + num2 + "/" + length));
					ctx.Resp.Stream = fileStream;
					ctx.Resp.StreamOffset = num;
					ctx.Resp.StreamCount = num2 - num + 1;
				}
				else
				{
					ctx.Resp.Code = 416;
					ctx.Resp.Status = "Requested Range Not Satisfiable";
					fileStream.Close();
				}
			}
			else
			{
				ctx.Resp.Stream = fileStream;
				ctx.Resp.StreamOffset = 0L;
				ctx.Resp.StreamCount = length;
			}
		}

		private static string Esc2(string s)
		{
			return (s ?? "").Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
		}

		public static bool AuthOk(HttpCtx ctx)
		{
			string password = ctx.Cfg.Password;
			string text = ctx.Req.RemoteIp ?? "";
			if (VisitorGate.Admin(ctx) || text == "127.0.0.1" || text == "::1")
			{
				return true;
			}
			if (FileActions.HasGlobalSession(ctx))
			{
				return true;
			}
			if (string.IsNullOrEmpty(password))
			{
				return true;
			}
			string text2 = ctx.Req.Header("Authorization", "");
			if (string.IsNullOrEmpty(text2) || text2.Length < 7)
			{
				return false;
			}
			try
			{
				string text3 = Encoding.UTF8.GetString(Convert.FromBase64String(text2.Substring(6).Trim()));
				int num = text3.IndexOf(':');
				string text4 = ((num < 0) ? "" : text3.Substring(num + 1));
				return text4 == password;
			}
			catch
			{
				return false;
			}
		}

		[DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
		private static extern bool GetDiskFreeSpaceEx(string root, out ulong available, out ulong total, out ulong free);

		internal static string DiskRoot(string path)
		{
			if (path.StartsWith("\\\\?\\UNC\\", StringComparison.OrdinalIgnoreCase))
			{
				path = "\\\\" + path.Substring(8);
			}
			else if (path.StartsWith("\\\\?\\"))
			{
				path = path.Substring(4);
			}
			return Path.GetPathRoot(Path.GetFullPath(path)).TrimEnd('\\').ToUpperInvariant();
		}

		internal static string DiskCapacity(string dir)
		{
			ulong available;
			ulong total;
			ulong free;
			if (!GetDiskFreeSpaceEx(DiskRoot(dir) + "\\", out available, out total, out free))
			{
				return "null";
			}
			return "[" + total + "," + available + "]";
		}

		private static string DiskBar(string path, HashSet<string> shown = null)
		{
			try
			{
				string text = DiskRoot(path);
				if (shown != null && !shown.Add(text))
				{
					return "";
				}
				ulong available;
				ulong total;
				ulong free;
				if (!GetDiskFreeSpaceEx(text + "\\", out available, out total, out free))
				{
					available = (total = 0uL);
				}
				string text2 = ((text.Length == 2) ? text : "");
				return "<span data-drive='" + text2 + "' data-total='" + total + "' data-free='" + available + "'></span>";
			}
			catch
			{
				return "<span data-total='0'></span>";
			}
		}

		private static string BrowserUI()
		{
			using (Stream stream = typeof(Pages).Assembly.GetManifestResourceStream("browser.html"))
			{
				if (stream == null)
				{
					return "";
				}
				using (StreamReader streamReader = new StreamReader(stream, Encoding.UTF8))
				{
					return streamReader.ReadToEnd().Replace("__ICON_REV__", Branding.Version);
				}
			}
		}

		public static string ShareRootPage(HttpCtx ctx)
		{
			StringBuilder stringBuilder = new StringBuilder();
			Dictionary<string, string> dictionary = Dav.RootMap(ctx.Cfg);
			stringBuilder.Append("<!doctype html><html lang=\"zh-CN\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width,initial-scale=1\"><title>熙俊快传 · XunDrop 3.0.2 Pro</title><style>").Append("\n*{box-sizing:border-box;margin:0;padding:0}\nbody{font-family:'Segoe UI','Microsoft YaHei UI',-apple-system,sans-serif;color:#e9edf7;min-height:100vh;padding:26px;background:radial-gradient(1100px 620px at 10% -8%,rgba(59,108,246,.30),transparent 55%),radial-gradient(950px 700px at 96% 108%,rgba(139,92,246,.24),transparent 58%),radial-gradient(760px 520px at 70% 30%,rgba(52,150,246,.14),transparent 55%),linear-gradient(160deg,#141b2e,#101623);background-attachment:fixed}\n.wrap{max-width:760px;margin:0 auto}\n.card{background:rgba(27,34,52,.66);backdrop-filter:blur(18px) saturate(150%);-webkit-backdrop-filter:blur(18px) saturate(150%);border:1px solid rgba(110,130,190,.28);border-radius:16px;padding:20px 22px;margin-bottom:16px;box-shadow:0 8px 24px rgba(0,0,0,.30)}\nh1{font-size:22px;font-weight:700;letter-spacing:.5px}\n.sub{color:#8b94ab;font-size:12px;margin-top:4px}\n.row{display:flex;align-items:center;gap:12px}\n.spread{justify-content:space-between}\n.dot{width:10px;height:10px;border-radius:50%;background:#5b6478;flex:none}\n.dot.on{background:#34d199;box-shadow:0 0 0 4px rgba(52,209,153,.15)}\n.pill{background:#3b6cf6;color:#fff;border:0;border-radius:10px;padding:10px 18px;font-size:14px;font-weight:600;cursor:pointer}\n.pill:hover{background:#4f7dff}\n.pill.gray{background:#242e48;color:#c9d2ea}\n.pill.gray:hover{background:#2e3a5c}\n.pill.danger{background:#3a2534;color:#ff9db1}\n.path{background:rgba(18,24,40,.65);backdrop-filter:blur(8px);border:1px solid rgba(110,130,190,.25);border-radius:10px;padding:10px 14px;font-size:13px;color:#c9d2ea;flex:1;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}\ninput{background:rgba(18,24,40,.65);border:1px solid rgba(110,130,190,.25);border-radius:10px;padding:10px 14px;font-size:13px;color:#e9edf7;outline:none;width:220px}\ninput:focus{border-color:#3b6cf6}\n.dev{display:flex;align-items:center;gap:12px;padding:12px 14px;border-radius:12px;background:rgba(20,26,44,.60);backdrop-filter:blur(10px);-webkit-backdrop-filter:blur(10px);margin-bottom:8px}\n.dev:hover{background:#1e2740}\n.dev .info{flex:1}\n.dev .nm{font-size:14px;font-weight:600}\n.dev .meta{font-size:12px;color:#8b94ab;margin-top:2px}\n.badge{font-size:11px;padding:3px 8px;border-radius:999px;background:#242e48;color:#c9d2ea}\n.off{opacity:.55}\ntable{width:100%;border-collapse:collapse;font-size:13px}\nth{color:#8b94ab;text-align:left;font-weight:600;font-size:12px;padding:8px 10px;border-bottom:1px solid #2a3550}\ntd{padding:9px 10px;border-bottom:1px solid #232c44}\ntd a{color:#e9edf7;text-decoration:none}\ntd a:hover{color:#4f7dff}\n.crumb a{color:#8b94ab;text-decoration:none}.crumb a:hover{color:#4f7dff}\n.toast{position:fixed;left:50%;transform:translateX(-50%);bottom:26px;background:#242e48;border:1px solid #2a3550;color:#e9edf7;padding:10px 20px;border-radius:12px;font-size:13px;opacity:0;transition:.25s;pointer-events:none;z-index:9}\n.toast.show{opacity:1}\n.del{background:none;border:0;color:#ff9db1;cursor:pointer;font-size:12px;padding:4px 8px;border-radius:8px}\n.del:hover{background:#3a2534}\n.switch{position:relative;display:inline-block;width:46px;height:24px;flex:none}\n.switch input{display:none}\n.slider{position:absolute;inset:0;background:#2a3550;border-radius:999px;transition:.2s;cursor:pointer}\n.slider:before{content:'';position:absolute;width:18px;height:18px;border-radius:50%;background:#c9d2ea;top:3px;left:3px;transition:.2s}\n.switch input:checked + .slider{background:#3b6cf6}\n.switch input:checked + .slider:before{transform:translateX(22px);background:#fff}\n.lbl{font-size:13px;color:#c9d2ea}\n.sh{display:flex;align-items:center;gap:12px;padding:14px;border-radius:12px;background:rgba(20,26,44,.60);border:1px solid rgba(110,130,190,.16);margin-bottom:10px;text-decoration:none;color:#e9edf7}.sh:last-child{margin-bottom:0}.sh:hover{background:#1e2740;border-color:rgba(110,130,190,.36)}.sh .ic{width:34px;height:34px;border-radius:10px;flex:none;display:flex;align-items:center;justify-content:center;background:linear-gradient(135deg,#3B6CF6,#7C9BFF)}.sh .nm{font-size:14px;font-weight:600;flex:1;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}.sh .pt{font-size:12px;color:#8b94ab;max-width:45%;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}.sh .go{color:#8b94ab;font-size:18px;line-height:1}\n@media (max-width:640px){\nhtml,body{max-width:100%;overflow-x:clip}\n*{min-width:0}\n.wrap{width:100%;max-width:100%}\nbody{padding:14px 10px}\n.card{padding:14px 14px;border-radius:16px;margin-bottom:12px;max-width:100%}\nh1{font-size:19px}\n.row{flex-wrap:wrap;gap:10px;max-width:100%}\n.row>*{max-width:100%}\n.spread{flex-wrap:wrap}\n.spread>.row{width:100%;justify-content:flex-start}\n.row .path{flex:1 1 100%;order:-1}\ninput#mip{flex:1 1 100%;width:100%}\ninput[type=file]{display:none!important}\n.pill{white-space:nowrap;flex:none}\n.dev{flex-wrap:wrap}\n.dev .info{flex:1 1 55%}\ntable{display:block;width:100%}\ntable tbody{display:block;width:100%}\ntable tr{display:block;position:relative;background:rgba(18,24,40,.55);border:1px solid rgba(110,130,190,.22);border-radius:12px;margin-bottom:8px;padding:12px 14px}\ntable th{display:none}\ntable tr.hd{display:none}\ntable td{display:inline;border:0;padding:0;font-size:12px;color:#8b94ab;word-break:break-all}\ntable td:first-child{display:block;font-size:15px;font-weight:600;color:#e9edf7;margin-bottom:5px;padding-right:46px}\ntable td[data-l]:before{content:attr(data-l) \" \"}\ntable td[data-l]+td[data-l]:before{content:\"· \" attr(data-l) \" \"}\ntable td.op{position:absolute;right:8px;top:6px;padding:0;display:block}\n.toast{bottom:auto;top:14px;left:12px;right:12px;width:auto;transform:none;text-align:center}\n}\n");
			stringBuilder.Append("</style></head><body><div class=\"wrap\">");
			stringBuilder.Append("<div class=\"card\"><h1 style=\"font-size:18px\">熙俊快传 · 共享目录</h1><div class=\"sub\">共 ").Append(dictionary.Count).Append(" 个共享文件夹")
				.Append(ctx.Cfg.AllowWrite ? " · 可读写" : " · 只读")
				.Append((ctx.Cfg.Password == "") ? " · 无全局密码" : " · 已设全局密码")
				.Append("</div></div>");
			stringBuilder.Append("<div class=\"card\">");
			HashSet<string> shown = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			foreach (KeyValuePair<string, string> item in dictionary)
			{
				stringBuilder.Append("<a class=\"sh\" href=\"/files/").Append(Uri.EscapeDataString(item.Key)).Append("/\">");
				stringBuilder.Append("<span class=\"ic\"><svg viewBox=\"0 0 24 24\" width=\"18\" height=\"18\" fill=\"#fff\"><path d=\"M3 6.8A2.8 2.8 0 0 1 5.8 4H9l2 2h7.2A2.8 2.8 0 0 1 21 8.8v8.4A2.8 2.8 0 0 1 18.2 20H5.8A2.8 2.8 0 0 1 3 17.2z\"/></svg></span>");
				stringBuilder.Append("<span class=\"nm\">").Append(Esc2(item.Key)).Append("</span>");
				stringBuilder.Append(DiskBar(item.Value, shown));
				stringBuilder.Append("<span class=\"go\">›</span></a>");
			}
			stringBuilder.Append("</div></div>").Append(BrowserUI()).Append("</body></html>");
			return stringBuilder.ToString();
		}

		public static string DirPage(HttpCtx ctx, string rel, string full)
		{
			StringBuilder stringBuilder = new StringBuilder();
			List<string> list = new List<string>();
			List<string> list2 = new List<string>();
			try
			{
				string[] directories = Directory.GetDirectories(full);
				foreach (string path in directories)
				{
					if (!FileActions.RecycleFolder(path))
					{
						list.Add(Path.GetFileName(path));
					}
				}
			}
			catch
			{
			}
			try
			{
				string[] files = Directory.GetFiles(full);
				foreach (string path2 in files)
				{
					list2.Add(Path.GetFileName(path2));
				}
			}
			catch
			{
			}
			list.Sort(StringComparer.OrdinalIgnoreCase);
			list2.Sort(StringComparer.OrdinalIgnoreCase);
			bool allowWrite = ctx.Cfg.AllowWrite;
			string text = "/files/" + rel.Replace('\\', '/');
			if (text.Length == 0 || !text.EndsWith("/"))
			{
				text += "/";
			}
			foreach (string item in list)
			{
				string s = Uri.EscapeDataString(item);
				stringBuilder.Append("<tr data-time=\"" + Directory.GetLastWriteTimeUtc(Path.Combine(full, item)).Ticks + "\"><td>\ud83d\udcc1 <a href=\"").Append(Esc2(s)).Append("/\">")
					.Append(Esc2(item))
					.Append("</a></td><td data-l=\"大小\">—</td><td data-l=\"修改\">" + Directory.GetLastWriteTime(Path.Combine(full, item)).ToString("yyyy-MM-dd HH:mm") + "</td>");
				stringBuilder.Append("</tr>");
			}
			foreach (string item2 in list2)
			{
				string text2 = Path.Combine(full, item2);
				string s2 = Uri.EscapeDataString(item2);
				long num = 0L;
				string value = "—";
				try
				{
					num = new FileInfo(text2).Length;
					value = HumanSize(num);
				}
				catch
				{
				}
				string value2 = "—";
				try
				{
					value2 = File.GetLastWriteTime(text2).ToString("MM-dd HH:mm");
				}
				catch
				{
				}
				stringBuilder.Append("<tr data-size=\"" + num + "\" data-time=\"" + File.GetLastWriteTimeUtc(text2).Ticks + "\"><td><a href=\"").Append(Esc2(s2)).Append("\">")
					.Append(Esc2(item2))
					.Append("</a></td><td data-l=\"大小\">")
					.Append(value)
					.Append("</td><td data-l=\"修改\">")
					.Append(value2)
					.Append("</td>");
				stringBuilder.Append("</tr>");
			}
			if (list.Count == 0 && list2.Count == 0)
			{
				stringBuilder.Append("<tr><td colspan='4' style='color:#8b94ab'>空文件夹</td></tr>");
			}
			if (rel != "")
			{
				string text3 = rel.Replace('\\', '/').TrimEnd('/');
				int num2 = text3.LastIndexOf('/');
				if (num2 > 0)
				{
					string text8 = "/files/" + text3.Substring(0, num2) + "/";
				}
			}
			string text4 = "<a href=\"/files/\">根目录</a>";
			string text5 = "";
			if (rel != "")
			{
				string[] array = rel.Replace('\\', '/').Split('/');
				foreach (string text6 in array)
				{
					if (!(text6 == ""))
					{
						text5 = ((text5 == "") ? text6 : (text5 + "/" + text6));
						string text7 = text4;
						text4 = text7 + " / <a href=\"/files/" + Uri.EscapeDataString(text5) + "/\">" + Esc2(text6) + "</a>";
					}
				}
			}
			return "<!doctype html><html lang=\"zh-CN\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width,initial-scale=1\"><title>熙俊快传 · XunDrop 3.0.2 Pro</title><style>\n*{box-sizing:border-box;margin:0;padding:0}\nbody{font-family:'Segoe UI','Microsoft YaHei UI',-apple-system,sans-serif;color:#e9edf7;min-height:100vh;padding:26px;background:radial-gradient(1100px 620px at 10% -8%,rgba(59,108,246,.30),transparent 55%),radial-gradient(950px 700px at 96% 108%,rgba(139,92,246,.24),transparent 58%),radial-gradient(760px 520px at 70% 30%,rgba(52,150,246,.14),transparent 55%),linear-gradient(160deg,#141b2e,#101623);background-attachment:fixed}\n.wrap{max-width:760px;margin:0 auto}\n.card{background:rgba(27,34,52,.66);backdrop-filter:blur(18px) saturate(150%);-webkit-backdrop-filter:blur(18px) saturate(150%);border:1px solid rgba(110,130,190,.28);border-radius:16px;padding:20px 22px;margin-bottom:16px;box-shadow:0 8px 24px rgba(0,0,0,.30)}\nh1{font-size:22px;font-weight:700;letter-spacing:.5px}\n.sub{color:#8b94ab;font-size:12px;margin-top:4px}\n.row{display:flex;align-items:center;gap:12px}\n.spread{justify-content:space-between}\n.dot{width:10px;height:10px;border-radius:50%;background:#5b6478;flex:none}\n.dot.on{background:#34d199;box-shadow:0 0 0 4px rgba(52,209,153,.15)}\n.pill{background:#3b6cf6;color:#fff;border:0;border-radius:10px;padding:10px 18px;font-size:14px;font-weight:600;cursor:pointer}\n.pill:hover{background:#4f7dff}\n.pill.gray{background:#242e48;color:#c9d2ea}\n.pill.gray:hover{background:#2e3a5c}\n.pill.danger{background:#3a2534;color:#ff9db1}\n.path{background:rgba(18,24,40,.65);backdrop-filter:blur(8px);border:1px solid rgba(110,130,190,.25);border-radius:10px;padding:10px 14px;font-size:13px;color:#c9d2ea;flex:1;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}\ninput{background:rgba(18,24,40,.65);border:1px solid rgba(110,130,190,.25);border-radius:10px;padding:10px 14px;font-size:13px;color:#e9edf7;outline:none;width:220px}\ninput:focus{border-color:#3b6cf6}\n.dev{display:flex;align-items:center;gap:12px;padding:12px 14px;border-radius:12px;background:rgba(20,26,44,.60);backdrop-filter:blur(10px);-webkit-backdrop-filter:blur(10px);margin-bottom:8px}\n.dev:hover{background:#1e2740}\n.dev .info{flex:1}\n.dev .nm{font-size:14px;font-weight:600}\n.dev .meta{font-size:12px;color:#8b94ab;margin-top:2px}\n.badge{font-size:11px;padding:3px 8px;border-radius:999px;background:#242e48;color:#c9d2ea}\n.off{opacity:.55}\ntable{width:100%;border-collapse:collapse;font-size:13px}\nth{color:#8b94ab;text-align:left;font-weight:600;font-size:12px;padding:8px 10px;border-bottom:1px solid #2a3550}\ntd{padding:9px 10px;border-bottom:1px solid #232c44}\ntd a{color:#e9edf7;text-decoration:none}\ntd a:hover{color:#4f7dff}\n.crumb a{color:#8b94ab;text-decoration:none}.crumb a:hover{color:#4f7dff}\n.toast{position:fixed;left:50%;transform:translateX(-50%);bottom:26px;background:#242e48;border:1px solid #2a3550;color:#e9edf7;padding:10px 20px;border-radius:12px;font-size:13px;opacity:0;transition:.25s;pointer-events:none;z-index:9}\n.toast.show{opacity:1}\n.del{background:none;border:0;color:#ff9db1;cursor:pointer;font-size:12px;padding:4px 8px;border-radius:8px}\n.del:hover{background:#3a2534}\n.switch{position:relative;display:inline-block;width:46px;height:24px;flex:none}\n.switch input{display:none}\n.slider{position:absolute;inset:0;background:#2a3550;border-radius:999px;transition:.2s;cursor:pointer}\n.slider:before{content:'';position:absolute;width:18px;height:18px;border-radius:50%;background:#c9d2ea;top:3px;left:3px;transition:.2s}\n.switch input:checked + .slider{background:#3b6cf6}\n.switch input:checked + .slider:before{transform:translateX(22px);background:#fff}\n.lbl{font-size:13px;color:#c9d2ea}\n.sh{display:flex;align-items:center;gap:12px;padding:14px;border-radius:12px;background:rgba(20,26,44,.60);border:1px solid rgba(110,130,190,.16);margin-bottom:10px;text-decoration:none;color:#e9edf7}.sh:last-child{margin-bottom:0}.sh:hover{background:#1e2740;border-color:rgba(110,130,190,.36)}.sh .ic{width:34px;height:34px;border-radius:10px;flex:none;display:flex;align-items:center;justify-content:center;background:linear-gradient(135deg,#3B6CF6,#7C9BFF)}.sh .nm{font-size:14px;font-weight:600;flex:1;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}.sh .pt{font-size:12px;color:#8b94ab;max-width:45%;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}.sh .go{color:#8b94ab;font-size:18px;line-height:1}\n@media (max-width:640px){\nhtml,body{max-width:100%;overflow-x:clip}\n*{min-width:0}\n.wrap{width:100%;max-width:100%}\nbody{padding:14px 10px}\n.card{padding:14px 14px;border-radius:16px;margin-bottom:12px;max-width:100%}\nh1{font-size:19px}\n.row{flex-wrap:wrap;gap:10px;max-width:100%}\n.row>*{max-width:100%}\n.spread{flex-wrap:wrap}\n.spread>.row{width:100%;justify-content:flex-start}\n.row .path{flex:1 1 100%;order:-1}\ninput#mip{flex:1 1 100%;width:100%}\ninput[type=file]{display:none!important}\n.pill{white-space:nowrap;flex:none}\n.dev{flex-wrap:wrap}\n.dev .info{flex:1 1 55%}\ntable{display:block;width:100%}\ntable tbody{display:block;width:100%}\ntable tr{display:block;position:relative;background:rgba(18,24,40,.55);border:1px solid rgba(110,130,190,.22);border-radius:12px;margin-bottom:8px;padding:12px 14px}\ntable th{display:none}\ntable tr.hd{display:none}\ntable td{display:inline;border:0;padding:0;font-size:12px;color:#8b94ab;word-break:break-all}\ntable td:first-child{display:block;font-size:15px;font-weight:600;color:#e9edf7;margin-bottom:5px;padding-right:46px}\ntable td[data-l]:before{content:attr(data-l) \" \"}\ntable td[data-l]+td[data-l]:before{content:\"· \" attr(data-l) \" \"}\ntable td.op{position:absolute;right:8px;top:6px;padding:0;display:block}\n.toast{bottom:auto;top:14px;left:12px;right:12px;width:auto;transform:none;text-align:center}\n}\n" + TransferCss() + "</style></head><body><div class=\"wrap\"><div class=\"card\"><div class=\"row spread\"><div><h1 style=\"font-size:18px\">共享文件</h1><div class=\"sub crumb\">" + text4 + "</div></div>" + (allowWrite ? "<div class=\"row\"><button class=\"pill gray\" onclick=\"document.getElementById('upfile2').click()\">上传文件</button><button class='pill gray' onclick=\"this.nextElementSibling.click()\">上传文件夹</button><input type='file' hidden multiple webkitdirectory directory onchange=\"uploadTo(this)\"><input type=\"file\" id=\"upfile2\" multiple style=\"display:none\" onchange=\"uploadTo(this)\"><button class=\"pill gray\" id=\"newFolder8\">新建文件夹</button></div>" : "<div class=\"row\"><span class=\"sub\">只读模式</span></div>") + "</div></div>" + DiskBar(full) + "<div class=\"card\"><table><tr class=\"hd\"><th>名称</th><th style='width:90px'>大小</th><th style='width:110px'>修改</th><th style='width:70px'></th></tr>" + stringBuilder.ToString() + "</table></div><div class=\"toast\" id=\"toast\"></div><script>function toast(m){const t=document.getElementById('toast');t.textContent=m;t.classList.add('show');setTimeout(()=>t.classList.remove('show'),2000)}\nasync function uploadTo(inp){const fs=inp.files;if(!fs.length)return;const rel=decodeURIComponent(location.pathname).replace(/^\\/files\\/?/,'').replace(/\\/$/,'');toast('上传中…共 '+fs.length+' 个');let ok=0;for(const f of fs){const fd=new FormData();fd.append('path',rel);fd.append('file',f,f.name);try{const r=await(await fetch('/api/upload',{method:'POST',body:fd})).json();if(r.ok)ok++;else{toast(r.error||'上传失败');break}}catch(e){toast('上传中断');break}}if(ok>0)toast('已上传 '+ok+' 个文件');inp.value='';setTimeout(()=>location.reload(),800)}</script><script>" + TransferJs() + "_dlBind();</script></div>" + BrowserUI() + "</body></html>";
		}

		public static string DavDirPage(HttpCtx ctx, string rel)
		{
			return "<meta charset='utf-8'>熙俊快传共享目录：<a href='/files/" + string.Join("/", rel.Replace('\\', '/').Split('/').Select(Uri.EscapeDataString)
				.ToArray()) + "'>浏览器打开</a>";
		}
	}
	internal static class Autostart
	{
		private const string RunKey = "Software\\Microsoft\\Windows\\CurrentVersion\\Run";

		private const string ValueName = "熙俊快传";

		public static bool IsSet()
		{
			try
			{
				using (RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run"))
				{
					return registryKey != null && registryKey.GetValue("熙俊快传") != null;
				}
			}
			catch
			{
				return false;
			}
		}

		public static bool Set(bool on, out string err)
		{
			err = "";
			try
			{
				using (RegistryKey registryKey = Registry.CurrentUser.CreateSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run"))
				{
					if (on)
					{
						string fileName = Process.GetCurrentProcess().MainModule.FileName;
						registryKey.SetValue("熙俊快传", "\"" + fileName + "\" --reconnect");
					}
					else if (registryKey.GetValue("熙俊快传") != null)
					{
						registryKey.DeleteValue("熙俊快传");
					}
				}
				return true;
			}
			catch (Exception ex)
			{
				err = ex.Message;
				return false;
			}
		}
	}
    // Only manage drive letters successfully created by this process.
    internal static class Disk272
    {
        [DllImport("mpr.dll", CharSet=CharSet.Unicode, ExactSpelling=true)]
        static extern int WNetGetConnectionW(string local, StringBuilder remote, ref int length);
        [DllImport("mpr.dll", CharSet=CharSet.Unicode, ExactSpelling=true)]
        static extern int WNetCancelConnection2W(string local, int flags, bool force);
        sealed class Mapping {
            internal string Path,Remote;
            internal bool Peer;
        }
        static readonly Dictionary<string,Mapping> owned=new Dictionary<string,Mapping>();
        static readonly object gate=new object();
        internal static volatile bool Closing;
        internal static volatile string First;
        internal static volatile int Count;
        static void Update(){
            First=owned.Keys.FirstOrDefault();
            Count=owned.Count;
        }
        static string Canonical(string name){
            var i=name.IndexOf(@"\DavWWWRoot\",StringComparison.OrdinalIgnoreCase);
            if(i>1 && name.IndexOf('\\',2)==i)name=name.Remove(i,11);
            return name.TrimEnd('\\');
        }
        static bool Matches(string drive,Mapping map){
            int size=32768;var name=new StringBuilder(size);
            int code=WNetGetConnectionW(drive,name,ref size);
            if(code==2250)return false;
            if(code!=0&&!(code==1201&&name.Length>0))throw new IOException("无法确认盘符 "+drive+" ("+code+")");
            return String.Equals(Canonical(name.ToString()),Canonical(map.Remote),StringComparison.OrdinalIgnoreCase);
        }
        static void Forget(string drive){
            var m=owned[drive];owned.Remove(drive);Update();
            if(m.Peer)lock(MountManager.Drives)MountManager.Drives.Remove(drive);
        }
        static void Prune(){
            foreach(var pair in owned.ToArray())
                if(!Matches(pair.Key,pair.Value))Forget(pair.Key);
        }
        internal static int Connect(string drive,string port,string rel,Config cfg,bool secure=true){
            lock(gate){
                if(Closing||!cfg.Running)throw new IOException("共享已关闭");
                Prune();
                if(owned.Values.Any(m=>!m.Peer&&String.Equals(m.Path,rel,StringComparison.OrdinalIgnoreCase)))throw new IOException("目录已挂载");
                var remote=Api.Remote269(port,rel,secure);
                int result=Api.Connect269(drive,port,rel,secure);
                if(result==0){
                    owned[drive]=new Mapping{Path=rel,Remote=remote};Update();
                    if(Closing||!cfg.Running)Drop(drive,true);
                }
                return result;
            }
        }
        internal static void TrackPeer(string drive,string remote,string path){
            lock(gate){
                owned[drive]=new Mapping{Path=path,Remote=remote,Peer=true};
                lock(MountManager.Drives)MountManager.Drives.Add(drive);
                Update();if(Closing)Drop(drive,true);
            }
        }
        static void Drop(string drive,bool force){
            if(!Matches(drive,owned[drive])){Forget(drive);return;}
            int code=WNetCancelConnection2W(drive,0,force);
            if(code!=0&&code!=2250)throw new IOException("取消挂载失败 "+drive+" · "+new System.ComponentModel.Win32Exception(code).Message);
            Forget(drive);
        }
        internal static void Disconnect(string drive,string rel){
            lock(gate){
                Mapping m;
                if(!owned.TryGetValue(drive,out m)||m.Peer||m.Path!=rel)throw new IOException("挂载记录已变化，请刷新");
                Drop(drive,false);
            }
        }
        internal static string Status(){
            lock(gate){
                Prune();
                return "{\"ok\":true,\"disks\":["+String.Join(",",owned.Where(p=>!p.Value.Peer).Select(p=>"{\"drive\":"+MiniJson.Q(p.Key)+",\"path\":"+MiniJson.Q(p.Value.Path)+"}"))+"]}";
            }
        }
        internal static string Release(bool? peer,bool force){
            lock(gate){
                var messages=new List<string>();
                foreach(var pair in owned.ToArray()){
                    if(peer.HasValue&&pair.Value.Peer!=peer.Value)continue;
                    try{Drop(pair.Key,force);messages.Add(pair.Key+" 已取消挂载");}
                    catch(Exception e){messages.Add(e.Message);}
                }
                return messages.Count==0?"当前没有挂载的磁盘":String.Join(" · ",messages);
            }
        }
        internal static void Check(Config cfg,bool online){
            lock(gate){
                Prune();
                foreach(var pair in owned.ToArray()){
                    if(pair.Value.Peer)continue;
                    bool valid=false;
                    try{valid=online&&cfg.Running&&Directory.Exists(FileActions.Resolve(cfg,pair.Value.Path));}catch{}
                    if(!valid)Drop(pair.Key,true);
                }
            }
        }
    }
	
    // Accept only an explicit request from a LAN web origin. No remote destination,
    // credentials or local filenames can be supplied by the web page.
    internal sealed class GuestLink {
        const int Port=18429;
        TcpListener server;
        readonly Action<Uri,string,bool> start;
        internal GuestLink(Action<Uri,string,bool> start){this.start=start;}
        internal void Start(){
            try{
                server=new TcpListener(IPAddress.Loopback,Port);
                server.ExclusiveAddressUse=true;
                server.Start(4);
                var thread=new Thread(Serve){IsBackground=true};thread.Start();
            }catch(SocketException){server=null;}
        }
        internal void Stop(){if(server!=null)server.Stop();}
        void Serve(){
            var reader=new HttpServer();
            while(!Disk272.Closing){
                try{
                    using(var c=server.AcceptTcpClient()){
                        c.ReceiveTimeout=c.SendTimeout=3500;
                        var stream=c.GetStream();
                        var r=reader.ReadRequest(stream);
                        if(r==null||r.Header("Host","")!="127.0.0.1:"+Port||r.BodyLen!=0)continue;
                        string origin=r.Header("Origin","");Uri u;
                        if(!Uri.TryCreate(origin,UriKind.Absolute,out u)||u.GetLeftPart(UriPartial.Authority)!=origin||
                           (u.Scheme!="http"&&u.Scheme!="https")||u.UserInfo!=""||u.HostNameType!=UriHostNameType.IPv4||
                           u.IsLoopback||!Lan.OnLink(u.Host)||u.Port<1)continue;
                        if(r.RawPath!="/mount"&&r.RawPath!="/folder")continue;
                        bool preflight=r.Method=="OPTIONS";string rel="";
                        if(!preflight){
                            if(r.Method!="POST"||r.Header("X-XunDrop","")!="1")continue;
                            rel=Uri.UnescapeDataString(r.Header("X-XunDrop-Path",""));
                            if(!Safe(rel))continue;
                        }
                        var data=Encoding.ASCII.GetBytes("HTTP/1.1 "+(preflight?"204 No Content":"202 Accepted")+"\r\nAccess-Control-Allow-Origin: "+origin+"\r\nAccess-Control-Allow-Methods: POST\r\nAccess-Control-Allow-Headers: X-XunDrop, X-XunDrop-Path\r\nAccess-Control-Allow-Private-Network: true\r\nConnection: close\r\nCache-Control: no-store\r\nContent-Length: 0\r\n\r\n");
                        stream.Write(data,0,data.Length);
                        if(!preflight)start(u,rel,r.RawPath=="/folder");
                    }
                }catch(ObjectDisposedException){return;}catch(SocketException){if(Disk272.Closing)return;}catch(Exception){}
            }
        }
        internal static bool Safe(string path){
            return path!=null&&path.Length<=1200&&path.Split('/').All(n=>n.Length>0&&n.Length<=255&&n.Trim()==n&&!n.EndsWith(".")&&
                n.IndexOfAny(Path.GetInvalidFileNameChars())<0&&!Regex.IsMatch(n,@"(?i)^(con|prn|aux|nul|com[0-9¹²³]|lpt[0-9¹²³]) *(?:\.|$)|[\u202a-\u202e\u2066-\u2069]"));
        }
    }
    internal sealed class GuestFolder {
        readonly Uri host;
        internal string Auth;
        internal int Count;
        internal GuestFolder(Uri origin){host=origin;}
        internal static string Encode(string rel){return string.Join("/",rel.Split('/').Select(s=>Uri.EscapeDataString(s)).ToArray());}
        HttpWebResponse Request(string rel,bool dir){
            if(!GuestLink.Safe(rel))throw new IOException("目录或文件名不受支持");
            var r=(HttpWebRequest)WebRequest.Create(new Uri(host,"/mnt/"+Encode(rel)+(dir?"/":"")));
            r.AllowAutoRedirect=false;r.Proxy=null;r.Timeout=12000;r.ReadWriteTimeout=60000;
            if(host.Scheme=="https")r.ServerCertificateValidationCallback=Lan.CheckPeer(host.Host,host.Port);
            if(!String.IsNullOrEmpty(Auth))r.Headers["Authorization"]=Auth;
            if(dir){r.Method="PROPFIND";r.Headers["Depth"]="1";r.ContentLength=0;}
            return (HttpWebResponse)r.GetResponse();
        }
        internal XmlDocument List(string rel){
            var xml=new XmlDocument();xml.XmlResolver=null;
            using(var res=Request(rel,true)){
                if((int)res.StatusCode!=207)throw new IOException("共享目录未响应");
                using(var xr=XmlReader.Create(res.GetResponseStream(),new XmlReaderSettings{XmlResolver=null,DtdProcessing=DtdProcessing.Prohibit,MaxCharactersInDocument=67108864}))xml.Load(xr);
            }
            return xml;
        }
        internal string Save(string rel,string parent,XmlDocument first){
            if(!GuestLink.Safe(rel)||!Lan.LocalPath(parent)||!Directory.Exists(parent))throw new IOException("请选择本机可写目录");
            var stage=Path.Combine(parent,".XunDrop-"+Guid.NewGuid().ToString("N")+".partial");
            Directory.CreateDirectory(stage);
            try{
                Copy(rel,stage,first);
                return FileActions.PublishLocal(stage,parent,rel.Split('/').Last(),true);
            }catch(Exception e){
                throw new IOException(e.Message+"\n未完成的内容保存在 "+stage,e);
            }
        }
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode,ExactSpelling=true,SetLastError=true)]
        static extern bool CreateDirectoryW(string path,IntPtr security);
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode,ExactSpelling=true,SetLastError=true)]
        static extern SafeFileHandle CreateFileW(string path,uint access,uint sharing,IntPtr security,uint mode,uint flags,IntPtr template);
        static FileStream NewFile(string file){
            if(file.Length<245)return new FileStream(file,FileMode.CreateNew,FileAccess.Write,FileShare.None,131072);
            var handle=CreateFileW(@"\\?\"+file,0x40000000,0,IntPtr.Zero,1,128,IntPtr.Zero);
            if(handle.IsInvalid)throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
            try{return new FileStream(handle,FileAccess.Write,131072);}
            catch{handle.Dispose();throw;}
        }
        void Copy(string rel,string dir,XmlDocument xml){
            var ns=new XmlNamespaceManager(xml.NameTable);ns.AddNamespace("d","DAV:");
            var rows=xml.SelectNodes("/d:multistatus/d:response",ns);
            if(rows.Count<1||rows[0].SelectSingleNode("d:propstat/d:prop/d:resourcetype/d:collection",ns)==null)throw new IOException("无法读取 "+rel);
            for(int i=1;i<rows.Count;i++){
                if(Disk272.Closing)throw new IOException("已取消");
                var p=rows[i].SelectSingleNode("d:propstat/d:prop",ns);
                var name=p["displayname","DAV:"].InnerText;
                if(name.Contains("/")||!GuestLink.Safe(name))throw new IOException("无法保留文件名 "+name);
                var path=Path.Combine(dir,name);var src=rel+"/"+name;
                if(Directory.Exists(path)||File.Exists(path))throw new IOException("文件名冲突 "+src);
                if(p.SelectSingleNode("d:resourcetype/d:collection",ns)!=null){
                    if(!CreateDirectoryW(@"\\?\"+path,IntPtr.Zero))throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
                    Copy(src,path,List(src));continue;
                }
                long size=long.Parse(p["getcontentlength","DAV:"].InnerText,CultureInfo.InvariantCulture);
                using(var res=Request(src,false)){
                    if(res.StatusCode!=HttpStatusCode.OK||res.ContentLength!=size)throw new IOException("源文件已变化 "+src);
                    using(var target=NewFile(path)){
                        res.GetResponseStream().CopyTo(target,131072);
                        if(target.Length!=size)throw new IOException("文件不完整 "+src);
                    }
                }
                Count++;
            }
        }
    }
internal class MountManager
	{
		public class Result
		{
			public bool Ok;

			public string Message = "";

			public string Detail = "";

			public string Drive = "";

			public bool NeedPw;
            public bool TryHttp276;
            public string PeerFingerprint;

			public bool PeerHasPw;
		}

		public static List<string> Drives = new List<string>();

		public static ProxyServer Proxy;

		public static string BasicAuth(string acc, string pw)
		{
			if (string.IsNullOrEmpty(acc))
			{
				acc = "guest";
			}
			return "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes(acc + ":" + pw));
		}

		static readonly object mountGate=new object();
        public static Result Mount(string ip, int port, Config cfg, string peerAuth,bool plain=false,string selected=null){
            lock(mountGate){
                if(Disk272.Closing)return new Result{Message="正在退出"};
                lock(Drives)if(Drives.Count!=0)return new Result{Message="请先取消已挂载的共享盘"};
                return MountCore(ip,port,cfg,peerAuth,plain,selected);
            }
        }
        internal static int CheckDavFolder(int port,string folder)
        {
            var req=(HttpWebRequest)WebRequest.Create("http://127.0.0.1:"+port+"/mnt/"+GuestFolder.Encode(folder)+"/");
            req.Method="PROPFIND";
            req.Headers["Depth"]="0";
            req.AllowAutoRedirect=false;
            req.Proxy=null;
            req.KeepAlive=false;
            req.Timeout=req.ReadWriteTimeout=9000;
            req.ContentLength=0;
            try{
                using(var response=(HttpWebResponse)req.GetResponse())return (int)response.StatusCode;
            }catch(WebException ex){
                using(var response=ex.Response as HttpWebResponse){
                    if(response!=null)return (int)response.StatusCode;
                }
                return ex.Status==WebExceptionStatus.Timeout?504:502;
            }
        }

        internal static string DavProblem(int status)
        {
            switch(status){
                case 401:return "共享主机要求验证，请检查账号和密码。";
                case 403:return "对方拒绝访问，请检查访客权限和共享目录权限。";
                case 404:return "对方的共享目录已不存在，请刷新设备列表。";
                case 502:return "无法连接对方的 WebDAV 服务，请检查共享协议、端口和证书信任。";
                case 504:return "读取对方共享目录超时，请检查网络和共享状态。";
                default:return "共享目录不可用，WebDAV 返回 HTTP "+status;
            }
        }

        static Result MountCore(string ip,int port,Config cfg,string peerAuth,bool plain,string selected)
        {
			Result result = new Result();
			if (!Lan.OnLink(ip))
			{
				result.Message = "挂载失败";
				result.Detail = "仅允许本机或同一局域网的私有 IPv4 地址";
				return result;
			}
			string text = null;
			bool flag = false;
			try
			{
				HttpWebRequest httpWebRequest = Lan.State(ip, port,plain);
                if(!plain)httpWebRequest.ServerCertificateValidationCallback=Lan.CheckPeer(ip,port,fp=>result.PeerFingerprint=fp);
				httpWebRequest.Timeout = 3500;
				httpWebRequest.ReadWriteTimeout = 3500;
				using (HttpWebResponse httpWebResponse = (HttpWebResponse)httpWebRequest.GetResponse())
				{
					using (StreamReader streamReader = new StreamReader(httpWebResponse.GetResponseStream(), Encoding.UTF8))
					{
						Dictionary<string, object> dictionary = MiniJson.Parse(streamReader.ReadToEnd()) as Dictionary<string, object>;
						if (dictionary != null)
						{
							object value;
							string text2 = (dictionary.TryGetValue("shareName", out value) ? (value as string) : null);
							if (string.IsNullOrEmpty(text2))
							{
								text2 = (dictionary.TryGetValue("share", out value) ? (value as string) : null);
							}
							object value2;
							if (!string.IsNullOrEmpty(text2) && text2 != "未设置共享文件夹")
							{
								int num = text2.LastIndexOf('/');
								if (num >= 0)
								{
									text2 = text2.Substring(num + 1);
								}
								num = text2.LastIndexOf('\\');
								if (num >= 0)
								{
									text2 = text2.Substring(num + 1);
								}
								if (text2.Trim() == "" || text2 == "/" || text2 == "\\" || text2.EndsWith(":"))
								{
									text2 = "";
								}
								text = text2;
							}
							else if (dictionary.TryGetValue("peers", out value2))
							{
								text = "";
							}
							if(dictionary.TryGetValue("running",out value)&&false.Equals(value)){
                                result.Message="对方已关闭共享";return result;
                            }
							object value3;
							if (dictionary.TryGetValue("hasPassword", out value3) && value3 is bool)
							{
								flag = (bool)value3;
							}
						}
					}
				}
			}
			catch(WebException ex){
                result.Message="挂载失败";
                var socket=ex.GetBaseException() as SocketException;
                string target=ip+":"+port;
                if(socket!=null && socket.SocketErrorCode==SocketError.ConnectionRefused)
                    result.Detail=target+" 拒绝连接，请核对对方共享链接端口及入站权限";
                else if(ex.Status==WebExceptionStatus.Timeout||ex.Status==WebExceptionStatus.ConnectFailure)
                    result.Detail=target+" 无法建立连接，请检查共享服务、网络及防火墙";
                else if(ex.Status==WebExceptionStatus.TrustFailure){
                    // Only the failing handshake may supply the displayed fingerprint.
                    result.Detail=target+" 证书未受信任，请核对证书、IP 和有效期";
                }
                else{
                    var resp=ex.Response as HttpWebResponse;
                    result.Detail=target+" "+(resp==null?ex.Status.ToString():"HTTP "+(int)resp.StatusCode);
                    result.TryHttp276=!plain&&resp==null;
                }
                if(ex.Response!=null)ex.Response.Close();
                return result;
            }
            catch{}
            if (text == null){
                result.Message = "挂载失败";
				result.TryHttp276=!plain;
                result.Detail = "连不上 " + ip + ":" + port + (plain?"，请检查 HTTP 服务及端口":"，请检查共享协议、端口和 HTTPS 证书信任");
				return result;
			}
			if(selected!=null)text=selected; if(!GuestLink.Safe(text))
            {
                result.Message = "挂载失败";
				result.Detail = "对方没有设置共享文件夹";
				return result;
			}
			if (flag && string.IsNullOrEmpty(peerAuth))
			{
				result.NeedPw = true;
				result.PeerHasPw = true;
				result.Message = "需要访问密码";
				result.Detail = "对方开启了密码保护";
				return result;
			}
			result.PeerHasPw = flag;
			string err;
			if (!EnsureWebClient(out err))
			{
				result.Message = "挂载失败";
				result.Detail = err;
				return result;
			}
			StopProxy();
			Proxy = new ProxyServer(ip, port){Plain276=plain};
			if (!string.IsNullOrEmpty(peerAuth))
			{
				Proxy.PeerAuth = peerAuth;
			}
			int num2 = Proxy.Start();
			if (num2 <= 0)
			{
				result.Message = "挂载失败";
				result.Detail = "本地代理启动失败";
				return result;
			}
			string text3 = Util.FreeDrive();
			if (text3 == null)
			{
				result.Message = "挂载失败";
				StopProxy();result.Detail = "没有空闲盘符";
				return result;
			}
			try{
                for(int attempt=0;attempt<2;attempt++){
                    int status=CheckDavFolder(num2,text);
                    if(status!=207){
                        result.Message="无法打开共享目录";
                        result.Detail=DavProblem(status);
                        if(status==401){result.NeedPw=true;result.PeerHasPw=true;}
                        StopProxy();return result;
                    }
                    int code=Api.Connect269(text3,num2.ToString(),text,false);
                    if(code==0 && Directory.Exists(text3+"\\")){
                        Disk272.TrackPeer(text3,Api.Remote269(num2.ToString(),text,false),text);
                        break;
                    }
                    if(code==0)TryDelete(text3);
                    if(attempt==0 && (code==53||code==67)){
                        StopProxy();
                        Proxy=new ProxyServer(ip,port){Plain276=plain,PeerAuth=peerAuth??""};
                        num2=Proxy.Start();
                        if(num2<=0)throw new IOException("本机 WebDAV 连接无法重建");
                        continue;
                    }
                    StopProxy();
                    result.Message="挂载失败";
                    result.Detail=code==0?"已连接但目录不可读，请确认共享目录与权限":("共享目录已响应，Windows 映射失败 "+code+" · "+new System.ComponentModel.Win32Exception(code).Message);
                    return result;
                }
            }catch(Exception ex){StopProxy();result.Message="挂载失败";result.Detail=ex.Message;return result;}
            cfg.LastIp = ip;
			cfg.LastPort = port;
			cfg.LastShare = text;
			cfg.Save();
			result.Ok = true;
			result.Drive = text3;
			result.Message = "已挂载到 " + text3 + " 盘（" + text + "）";
			return result;
		}

		private static void TryDelete(string drive)
		{
			try
			{
				string exe = Path.Combine(Environment.SystemDirectory, "net.exe");
				Util.RunProc(exe, "use " + drive + " /delete /y", 8000);
			}
			catch
			{
			}
		}

		public static void StopProxy()
		{
			if (Proxy != null)
			{
				Proxy.Stop();
				Proxy = null;
			}
		}

		public static string UnmountAll(bool force=false,bool peerOnly=false)
        {
            var result=Disk272.Release(peerOnly?(bool?)true:null,force);
            lock(Drives)if(Drives.Count==0)StopProxy();
            return result;
        }

        private static bool WebClientRunning()
		{
			Proc proc = Util.RunProc(Path.Combine(Environment.SystemDirectory, "sc.exe"), "query WebClient", 8000);
			if (proc.ExitCode == 0)
			{
				return proc.Output.Contains("RUNNING")||Regex.IsMatch(proc.Output,@"(?m)^\s*[^:\r\n]+:\s+4\s+");
			}
			return false;
		}

		public static bool EnsureWebClient(out string err)
		{
			err = "";
			if(WebClientRunning())return true;
            var service=Path.Combine(Environment.SystemDirectory,"sc.exe");
            Util.RunProc(service,"start WebClient",6000);
            if(WebClientRunning())return true;
            try{
                using(var p=Process.Start(new ProcessStartInfo(service,"start WebClient"){UseShellExecute=true,Verb="runas",WindowStyle=ProcessWindowStyle.Hidden})){p.WaitForExit(10000);}
            }catch(Exception ex){err="需要启动 Windows WebClient 服务："+ex.Message;return false;}
            for (int i = 0; i < 10; i++)
			{
				Thread.Sleep(400);
				if (WebClientRunning())
				{
					break;
				}
			}
			if (!WebClientRunning())
			{
				err = "WebClient 服务未能启动(请手动启动 WebDav 服务)";
				return false;
			}
			return true;
		}
	}
	internal class ProxyServer
	{
		private TcpListener _listener;

		private Thread _accept;

		private string _ip;

		private int _port;

		public volatile bool Running = true;

		public volatile string PeerAuth = "";
        public bool Plain276;

		public ProxyServer(string ip, int port)
		{
			_ip = ip;
			_port = port;
		}

		public int Start()
		{
			for (int i = 0; i < 3; i++)
			{
				try
				{
					_listener = new TcpListener(IPAddress.Loopback, 0);
					_listener.Start();
					_accept = new Thread(AcceptLoop);
					_accept.IsBackground = true;
					_accept.Start();
					return ((IPEndPoint)_listener.LocalEndpoint).Port;
				}
				catch
				{
					_listener = null;
				}
			}
			return -1;
		}

		public void Stop()
		{
			Running = false;
			try
			{
				if (_listener != null)
				{
					_listener.Stop();
				}
			}
			catch
			{
			}
		}

		private void AcceptLoop()
		{
			while (Running)
			{
				TcpClient c;
				try
				{
					c = _listener.AcceptTcpClient();
				}
				catch
				{
					break;
				}
				Thread thread = new Thread((ThreadStart)delegate
				{
					Serve(c);
				});
				thread.IsBackground = true;
				thread.Start();
			}
		}

		private static string ReadProxyLine(NetworkStream s)
		{
			StringBuilder stringBuilder = new StringBuilder();
			while (true)
			{
				int num = s.ReadByte();
				if (num < 0)
				{
					break;
				}
				switch (num)
				{
				case 13:
					continue;
				case 10:
					return stringBuilder.ToString();
				}
				stringBuilder.Append((char)num);
				if (stringBuilder.Length > 8192)
				{
					return null;
				}
			}
			return null;
		}

		private static string RewritePath(string path)
		{
			string text = path;
			if (text.StartsWith("/DavWWWRoot/", StringComparison.OrdinalIgnoreCase))
			{
				text = text.Substring("/DavWWWRoot".Length);
			}
			return text;
		}

		private void Serve(TcpClient client)
		{
			TcpClient tcpClient = null;
			try
			{
				client.ReceiveTimeout = 180000;
				client.SendTimeout = 180000;
				client.NoDelay = true;
				client.ReceiveBufferSize = 262144;
				client.SendBufferSize = 262144;
				NetworkStream stream = client.GetStream();
				while (Running)
				{
					StringBuilder stringBuilder = new StringBuilder();
					int num = 0;
					while (num < 131072)
					{
						int num2 = stream.ReadByte();
						if (num2 < 0)
						{
							return;
						}
						stringBuilder.Append((char)num2);
						num++;
						if (num >= 4 && stringBuilder.ToString(num - 4, 4) == "\r\n\r\n")
						{
							break;
						}
					}
					string text = stringBuilder.ToString();
					if (text.Length < 4)
					{
						break;
					}
					string[] array = text.Replace("\r\n", "\n").Split('\n');
					string[] array2 = array[0].Split(' ');
					if (array2.Length < 2)
					{
						break;
					}
					string value = array2[0];
					string path = array2[1];
					string value2 = RewritePath(path);
					StringBuilder stringBuilder2 = new StringBuilder();
					stringBuilder2.Append(value).Append(' ').Append(value2)
						.Append(' ')
						.Append((array2.Length >= 3) ? array2[2] : "HTTP/1.1")
						.Append("\r\n");
					long result = 0L;
					bool flag = false;
					bool flag2 = false;
					for (int i = 1; i < array.Length; i++)
					{
						string text2 = array[i];
						if (text2.Length == 0)
						{
							continue;
						}
						int num3 = text2.IndexOf(':');
						if (num3 <= 0)
						{
							continue;
						}
						string text3 = text2.Substring(0, num3).Trim();
						string text4 = text2.Substring(num3 + 1).Trim();
						if (text3.Equals("Host", StringComparison.OrdinalIgnoreCase))
						{
							stringBuilder2.Append("Host: ").Append(_ip).Append(':')
								.Append(_port)
								.Append("\r\n");
							continue;
						}
						if (text3.Equals("Connection", StringComparison.OrdinalIgnoreCase))
						{
							
							continue;
						}
						if (text3.Equals("Content-Length", StringComparison.OrdinalIgnoreCase))
						{
							long.TryParse(text4, out result);
						}
						if (text3.Equals("Transfer-Encoding", StringComparison.OrdinalIgnoreCase) && text4.ToLowerInvariant().Contains("chunked"))
						{
							flag = true;
						}
						if (text3.Equals("Authorization", StringComparison.OrdinalIgnoreCase))
                        {
                            if(PeerAuth=="")continue;
							if (PeerAuth != "")
							{
								stringBuilder2.Append("Authorization: ").Append(PeerAuth).Append("\r\n");
								flag2 = true;
							}
							else
							{
								stringBuilder2.Append(text3).Append(": ").Append(text4)
									.Append("\r\n");
							}
						}
						else
						{
							stringBuilder2.Append(text3).Append(": ").Append(text4)
								.Append("\r\n");
						}
					}
					if (PeerAuth != "" && !flag2)
					{
						stringBuilder2.Append("Authorization: ").Append(PeerAuth).Append("\r\n");
					}
					stringBuilder2.Append("Connection: close\r\n\r\n");
                    if (!Lan.OnLink(_ip))
					{
						break;
					}
					tcpClient = new TcpClient();
					tcpClient.Client.Ttl = 1;
					IAsyncResult asyncResult = tcpClient.BeginConnect(IPAddress.Parse(_ip), _port, null, null);
					if (!asyncResult.AsyncWaitHandle.WaitOne(6000, false))
					{
						SendErr(stream, "502 对方连接超时");
						break;
					}
					tcpClient.EndConnect(asyncResult);
					Stream sslStream=tcpClient.GetStream();
                    if(!Plain276){
                        var secure=new SslStream(sslStream,false,Lan.CheckPeer(_ip,_port));
                        secure.AuthenticateAsClient(_ip,null,SslProtocols.Tls12,false);sslStream=secure;
                    }
					byte[] bytes = Encoding.ASCII.GetBytes(stringBuilder2.ToString());
					sslStream.Write(bytes, 0, bytes.Length);
					if (result > 0)
					{
						byte[] array3 = new byte[65536];
						long num4 = result;
						while (num4 > 0)
						{
							int count = (int)Math.Min(array3.Length, num4);
							int num5 = stream.Read(array3, 0, count);
							if (num5 <= 0)
							{
								break;
							}
							sslStream.Write(array3, 0, num5);
							num4 -= num5;
						}
					}
					if (flag)
					{
						byte[] array4 = new byte[65536];
						while (true)
						{
							string text5 = ReadProxyLine(stream);
							if (text5 == null)
							{
								break;
							}
							string text6 = text5;
							int num6 = text6.IndexOf(';');
							if (num6 >= 0)
							{
								text6 = text6.Substring(0, num6);
							}
							int result2;
							if (!int.TryParse(text6.Trim(), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out result2))
							{
								break;
							}
							byte[] bytes2 = Encoding.ASCII.GetBytes(text5 + "\r\n");
							sslStream.Write(bytes2, 0, bytes2.Length);
							if (result2 <= 0)
							{
								string text7;
								do
								{
									text7 = ReadProxyLine(stream);
									if (text7 == null)
									{
										break;
									}
									byte[] bytes3 = Encoding.ASCII.GetBytes(text7 + "\r\n");
									sslStream.Write(bytes3, 0, bytes3.Length);
								}
								while (text7.Length != 0);
								break;
							}
							long num7 = result2;
							bool flag3 = false;
							while (num7 > 0)
							{
								int num8 = stream.Read(array4, 0, (int)Math.Min(array4.Length, num7));
								if (num8 <= 0)
								{
									flag3 = true;
									break;
								}
								sslStream.Write(array4, 0, num8);
								num7 -= num8;
							}
							if (flag3)
							{
								break;
							}
							ReadProxyLine(stream);
							byte[] bytes4 = Encoding.ASCII.GetBytes("\r\n");
							sslStream.Write(bytes4, 0, bytes4.Length);
						}
					}
					sslStream.Flush();
					byte[] array5 = new byte[65536];
					try
					{
						while (true)
						{
							int num9 = sslStream.Read(array5, 0, array5.Length);
							if (num9 > 0)
							{
								stream.Write(array5, 0, num9);
								stream.Flush();
								continue;
							}
							break;
						}
					}
					catch
					{
					}
					try
					{
						tcpClient.Close();
					}
					catch
					{
					}
					tcpClient = null;
				}
			}
			catch
			{
			}
			finally
			{
				try
				{
					if (tcpClient != null)
					{
						tcpClient.Close();
					}
				}
				catch
				{
				}
				try
				{
					client.Close();
				}
				catch
				{
				}
			}
		}

		private static void SendErr(NetworkStream cs, string msg)
		{
			try
			{
				byte[] bytes = Encoding.UTF8.GetBytes(msg);
				StringBuilder stringBuilder = new StringBuilder();
				stringBuilder.Append("HTTP/1.1 502 Bad Gateway\r\nConnection: close\r\nContent-Type: text/plain; charset=utf-8\r\nContent-Length: ").Append(bytes.Length).Append("\r\n\r\n");
				byte[] bytes2 = Encoding.ASCII.GetBytes(stringBuilder.ToString());
				cs.Write(bytes2, 0, bytes2.Length);
				cs.Write(bytes, 0, bytes.Length);
				cs.Flush();
			}
			catch
			{
			}
		}
	}
	internal static class UiTheme
	{
		public const int RCard = 14;

		public const int RCtl = 8;

		public const int PadX = 22;

		public const int Gap = 12;

		public static Color BgTop = Color.FromArgb(33, 42, 65);

		public static Color BgBot = Color.FromArgb(14, 19, 32);

		public static Color CardTop = Color.FromArgb(255, 37, 47, 71);

		public static Color CardBot = Color.FromArgb(255, 27, 35, 55);

		public static Color Card = Color.FromArgb(255, 26, 36, 55);

		public static Color CardEdge = Color.FromArgb(48, 65, 92);

		public static Color Accent = Color.FromArgb(59, 108, 246);

		public static Color AccentHover = Color.FromArgb(88, 133, 255);

		public static Color Text = Color.FromArgb(234, 238, 247);

		public static Color Sub = Color.FromArgb(175, 190, 215);

		public static Color Green = Color.FromArgb(52, 209, 153);

		public static Color GrayDot = Color.FromArgb(91, 100, 120);

		public static Color Danger = Color.FromArgb(255, 157, 177);

		public static Color DangerBg = Color.FromArgb(62, 39, 55);

		public static Color DangerHover = Color.FromArgb(90, 50, 74);

		public static Color Input = Color.FromArgb(255, 18, 24, 40);

		public static Color SelRow = Color.FromArgb(255, 48, 65, 104);

		public static Color RowBg = Color.FromArgb(255, 16, 22, 36);

		public static Color Ghost = Color.FromArgb(255, 40, 54, 78);

		public static Color GhostHover = Color.FromArgb(255, 58, 73, 107);

		public static Font F(float s)
		{
			return new Font("Microsoft YaHei UI", s);
		}

		public static Font FB(float s)
		{
			return new Font("Microsoft YaHei UI", s, FontStyle.Bold);
		}
	}
	internal static class Rx
	{
		public static GraphicsPath Round(Rectangle r, int d)
		{
			GraphicsPath graphicsPath = new GraphicsPath();
			if (r.Width <= 0 || r.Height <= 0)
			{
				graphicsPath.AddRectangle(new Rectangle(0, 0, 1, 1));
				return graphicsPath;
			}
			d = Math.Min(d, Math.Min(r.Width / 2, r.Height / 2));
			if (d < 1)
			{
				graphicsPath.AddRectangle(r);
				return graphicsPath;
			}
			graphicsPath.AddArc(r.X, r.Y, d * 2, d * 2, 180f, 90f);
			graphicsPath.AddArc(r.Right - d * 2, r.Y, d * 2, d * 2, 270f, 90f);
			graphicsPath.AddArc(r.Right - d * 2, r.Bottom - d * 2, d * 2, d * 2, 0f, 90f);
			graphicsPath.AddArc(r.X, r.Bottom - d * 2, d * 2, d * 2, 90f, 90f);
			graphicsPath.CloseFigure();
			return graphicsPath;
		}

		public static void SetRound(Control c, int d)
		{
			if (c.Width > 0 && c.Height > 0)
			{
				Region region = c.Region;
				c.Region = new Region(Round(new Rectangle(0, 0, c.Width, c.Height), d));
				if (region != null)
				{
					region.Dispose();
				}
			}
		}

		public static void HiQ(Graphics g)
		{
			g.SmoothingMode = SmoothingMode.AntiAlias;
			g.PixelOffsetMode = PixelOffsetMode.HighQuality;
			g.CompositingQuality = CompositingQuality.HighQuality;
		}
	}
	internal class RoundedButton : Control
	{
		public Color Fill = UiTheme.Accent;

		public Color FillHover = UiTheme.AccentHover;

		public Color TextColor = Color.White;

		public int Radius = UiTheme.RCtl;

		private bool _hover;

		private bool _down;

		public RoundedButton()
		{
			SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
			Font = UiTheme.FB(9.2f);
			Cursor = Cursors.Hand;
			BackColor = UiTheme.Card;
			base.Size = new Size(100, 38);
		}

		protected override void OnMouseEnter(EventArgs e)
		{
			_hover = true;
			Invalidate();
			base.OnMouseEnter(e);
		}

		protected override void OnMouseLeave(EventArgs e)
		{
			_hover = false;
			_down = false;
			Invalidate();
			base.OnMouseLeave(e);
		}

		protected override void OnMouseDown(MouseEventArgs e)
		{
			_down = true;
			Invalidate();
			base.OnMouseDown(e);
		}

		protected override void OnMouseUp(MouseEventArgs e)
		{
			_down = false;
			Invalidate();
			base.OnMouseUp(e);
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			Graphics graphics = e.Graphics;
			Rx.HiQ(graphics);
			Color color = ((_hover && base.Enabled) ? FillHover : Fill);
			if (_down && base.Enabled)
			{
				color = ControlPaint.Dark(color, 0.1f);
			}
			if (!base.Enabled)
			{
				color = Color.FromArgb(70, Fill);
			}
			using (GraphicsPath path = Rx.Round(new Rectangle(0, 0, base.Width, base.Height), Radius))
			{
				using (SolidBrush brush = new SolidBrush(color))
				{
					graphics.FillPath(brush, path);
				}
			}
			using (GraphicsPath path2 = Rx.Round(new Rectangle(0, 0, base.Width - 1, base.Height - 1), Radius))
			{
				using (Pen pen = new Pen(Color.FromArgb((_hover && base.Enabled) ? 32 : 10, 255, 255, 255)))
				{
					graphics.DrawPath(pen, path2);
				}
			}
			TextRenderer.DrawText(graphics, Text, Font, base.ClientRectangle, base.Enabled ? TextColor : Color.FromArgb(115, TextColor), TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter);
		}
	}
	internal class Card : Panel
	{
		public Label Title;

		public int ContentTop
		{
			get
			{
				if (Title != null)
				{
					return Math.Max(40,Title.Bottom + 9);
				}
				return 16;
			}
		}

		public Card(string title)
		{
			SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
			BackColor = UiTheme.Card;
			if (title != null && title != "")
			{
				Label label = new Label
				{
					Text = title,
					Font = UiTheme.FB(9.6f),
                    ForeColor = UiTheme.Text,
                    BackColor = UiTheme.Card,
					AutoSize = true,
					Location = new Point(18, 11)
				};
				base.Controls.Add(label);
				Title = label;
			}
		}

		public void SetTitle(string text)
		{
			if (Title != null)
			{
				Title.Text = text;
			}
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			Graphics graphics = e.Graphics;
			Rx.HiQ(graphics);
			if (base.Width <= 2 || base.Height <= 2)
			{
				return;
			}
			using (GraphicsPath path = Rx.Round(new Rectangle(0, 0, base.Width, base.Height), UiTheme.RCard))
			{
				using (SolidBrush brush = new SolidBrush(UiTheme.Card))
				{
					graphics.FillPath(brush, path);
				}
			}
			using (GraphicsPath path2 = Rx.Round(new Rectangle(0, 0, base.Width - 1, base.Height - 1), UiTheme.RCard))
			{
				using (Pen pen = new Pen(UiTheme.CardEdge))
				{
					graphics.DrawPath(pen, path2);
				}
			}
			base.OnPaint(e);
		}

		protected override void OnResize(EventArgs e)
		{
			base.OnResize(e);
			Rx.SetRound(this, UiTheme.RCard);
		}
	}
	internal class RoundedInput : Panel
	{
		public TextBox Box;

		public bool Focused2;

		private Label _ph;

		public string Placeholder
		{
			get
			{
				if (_ph != null)
				{
					return _ph.Text;
				}
				return "";
			}
			set
			{
				if (_ph != null)
				{
					_ph.Text = ((value == null) ? "" : value);
					SyncPh();
				}
			}
		}

		public RoundedInput(bool readOnly)
		{
			SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
			BackColor = UiTheme.Card;
			Box = new TextBox();
			Box.BorderStyle = BorderStyle.None;
			Box.BackColor = UiTheme.Input;
			Box.ForeColor = UiTheme.Text;
			Box.Font = UiTheme.F(10f);
			Box.ReadOnly = readOnly;
			if (readOnly)
			{
				Box.TabStop = false;
			}
			Box.TextChanged += delegate
			{
				Invalidate();
			};
			Box.GotFocus += delegate
			{
				Focused2 = true;
				SyncPh();
				Invalidate();
			};
			Box.LostFocus += delegate
			{
				Focused2 = false;
				SyncPh();
				Invalidate();
			};
			base.Controls.Add(Box);
			_ph = new Label();
			_ph.AutoSize = false;
			_ph.AutoEllipsis = true;
			_ph.BackColor = UiTheme.Input;
			_ph.ForeColor = UiTheme.Sub;
			_ph.Font = UiTheme.F(9.2f);
			_ph.TextAlign = ContentAlignment.MiddleLeft;
			_ph.Cursor = Cursors.IBeam;
			_ph.Click += delegate
			{
				Box.Focus();
			};
			_ph.Visible = false;
			base.Controls.Add(_ph);
			Box.TextChanged += delegate
			{
				SyncPh();
			};
			base.Size = new Size(200, 40);
		}

		private void SyncPh()
		{
			if (_ph != null)
			{
				bool flag = Box.Text == null || Box.Text.Length == 0;
				_ph.Visible = flag && !Focused2 && _ph.Text.Length > 0;
				if (_ph.Visible)
				{
					_ph.BringToFront();
				}
			}
		}

		protected override void OnResize(EventArgs e)
		{
			base.OnResize(e);
			if (Box != null)
			{
				int preferredHeight = Box.PreferredHeight;
				Box.SetBounds(14, Math.Max(1, (base.Height - preferredHeight) / 2), Math.Max(10, base.Width - 28), preferredHeight);
				if (_ph != null)
				{
					_ph.SetBounds(14, 1, Math.Max(10, base.Width - 28), Math.Max(10, base.Height - 2));
					_ph.Invalidate();
				}
			}
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			Graphics graphics = e.Graphics;
			Rx.HiQ(graphics);
			if (base.Width <= 2 || base.Height <= 2)
			{
				return;
			}
			using (GraphicsPath path = Rx.Round(new Rectangle(0, 0, base.Width, base.Height), UiTheme.RCtl))
			{
				using (SolidBrush brush = new SolidBrush(UiTheme.Input))
				{
					graphics.FillPath(brush, path);
				}
			}
			using (GraphicsPath path2 = Rx.Round(new Rectangle(0, 0, base.Width - 1, base.Height - 1), UiTheme.RCtl))
			{
				using (Pen pen = new Pen(Focused2 ? Color.FromArgb(150, UiTheme.Accent) : Color.FromArgb(46, 100, 130, 180)))
				{
					graphics.DrawPath(pen, path2);
				}
			}
		}
	}
	internal class ToggleSwitch : Control
	{
		public bool Checked;

		private bool _hover;

		public event EventHandler Toggled;

		public ToggleSwitch()
		{
			base.Size = new Size(44, 24);
			SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
			Cursor = Cursors.Hand;
			BackColor = UiTheme.Card;
		}

		protected override void OnMouseEnter(EventArgs e)
		{
			_hover = true;
			Invalidate();
			base.OnMouseEnter(e);
		}

		protected override void OnMouseLeave(EventArgs e)
		{
			_hover = false;
			Invalidate();
			base.OnMouseLeave(e);
		}

		protected override void OnClick(EventArgs e)
		{
			Checked = !Checked;
			Invalidate();
			if (this.Toggled != null)
			{
				this.Toggled(this, EventArgs.Empty);
			}
			base.OnClick(e);
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			Graphics graphics = e.Graphics;
			Rx.HiQ(graphics);
			Color color = (Checked ? UiTheme.Accent : Color.FromArgb(255, 52, 63, 88));
			if (_hover)
			{
				color = (Checked ? UiTheme.AccentHover : Color.FromArgb(255, 64, 77, 106));
			}
			using (SolidBrush brush = new SolidBrush(color))
			{
				graphics.FillPath(brush, Rx.Round(new Rectangle(0, 0, base.Width, base.Height), base.Height / 2));
			}
			int num = base.Height - 8;
			int num2 = (Checked ? (base.Width - num - 4) : 4);
			using (SolidBrush brush2 = new SolidBrush(Checked ? Color.White : Color.FromArgb(170, 210, 218, 235)))
			{
				graphics.FillEllipse(brush2, num2, 4, num, num);
			}
		}
	}
	internal class Dot : Control
	{
		public Color C = UiTheme.Green;

		public Dot()
		{
			SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
			base.Size = new Size(10, 10);
			BackColor = UiTheme.Card;
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			Graphics graphics = e.Graphics;
			Rx.HiQ(graphics);
			using (GraphicsPath graphicsPath = new GraphicsPath())
			{
				graphicsPath.AddEllipse(-2, -2, base.Width + 4, base.Height + 4);
				using (PathGradientBrush pathGradientBrush = new PathGradientBrush(graphicsPath))
				{
					pathGradientBrush.CenterColor = Color.FromArgb(90, C);
					pathGradientBrush.SurroundColors = new Color[1] { Color.FromArgb(0, C) };
					graphics.FillPath(pathGradientBrush, graphicsPath);
				}
			}
			using (SolidBrush brush = new SolidBrush(C))
			{
				graphics.FillEllipse(brush, 0, 0, base.Width, base.Height);
			}
		}
	}
	internal class Inset : Panel
	{
		public Inset()
		{
			SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
			BackColor = UiTheme.Card;
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			Graphics graphics = e.Graphics;
			Rx.HiQ(graphics);
			if (base.Width <= 2 || base.Height <= 2)
			{
				return;
			}
			using (GraphicsPath path = Rx.Round(new Rectangle(0, 0, base.Width, base.Height), 14))
			{
				using (SolidBrush brush = new SolidBrush(UiTheme.RowBg))
				{
					graphics.FillPath(brush, path);
				}
			}
			using (GraphicsPath path2 = Rx.Round(new Rectangle(0, 0, base.Width - 1, base.Height - 1), 14))
			{
				using (Pen pen = new Pen(Color.FromArgb(40, 110, 140, 190)))
				{
					graphics.DrawPath(pen, path2);
				}
			}
			base.OnPaint(e);
		}
	}
	internal class ChromeButton : Control
	{
		public int Kind;

		private bool _hover;

		public ChromeButton(int kind)
		{
			Kind = kind;
			SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
			base.Size = new Size(30, 28);
			Cursor = Cursors.Hand;
			BackColor = UiTheme.BgTop;
		}

		protected override void OnMouseEnter(EventArgs e)
		{
			_hover = true;
			Invalidate();
			base.OnMouseEnter(e);
		}

		protected override void OnMouseLeave(EventArgs e)
		{
			_hover = false;
			Invalidate();
			base.OnMouseLeave(e);
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			Graphics graphics = e.Graphics;
			Rx.HiQ(graphics);
			if (_hover)
			{
				Color color = ((Kind == 2) ? Color.FromArgb(255, 214, 66, 84) : Color.FromArgb(46, 255, 255, 255));
				using (SolidBrush brush = new SolidBrush(color))
				{
					graphics.FillPath(brush, Rx.Round(new Rectangle(0, 0, base.Width, base.Height), 9));
				}
			}
			Color color2 = ((_hover && Kind == 2) ? Color.White : UiTheme.Text);
			using (Pen pen = new Pen(color2, 1.2f))
			{
				int num = base.Width / 2;
				int num2 = base.Height / 2;
				if (Kind == 0)
				{
					graphics.DrawLine(pen, num - 5, num2, num + 5, num2);
					return;
				}
				if (Kind == 1)
				{
					graphics.DrawRectangle(pen, num - 5, num2 - 4, 10, 9);
					return;
				}
				graphics.DrawLine(pen, num - 5, num2 - 5, num + 5, num2 + 5);
				graphics.DrawLine(pen, num + 5, num2 - 5, num - 5, num2 + 5);
			}
		}
	}
	internal class WebConsoleForm30 : Form
	{
		private readonly MainForm _host;
		private Microsoft.Web.WebView2.WinForms.WebView2 _web;
		private Label _loading;
		private System.Windows.Forms.Timer _retry;
		private System.Windows.Forms.Timer _backgroundTrim30;
		private int _navTries;
		private bool _coreReady;
		private bool initializing28;

		public WebConsoleForm30(MainForm host)
		{
			_host=host;
			Text="熙俊快传 · XunDrop 3.0.2 Pro";
			StartPosition=FormStartPosition.CenterScreen;
			Size=new Size(1440,920);
			MinimumSize=new Size(980,680);
			Font=UiTheme.F(9f);
			BackColor=Color.White;
			try{Icon=host.Icon;}catch{}
			_loading=new Label{
				Dock=DockStyle.Fill,
				TextAlign=ContentAlignment.MiddleCenter,
				Text="正在启动 XunDrop 一体化控制台…",
				ForeColor=Color.FromArgb(70,80,100),
				Font=UiTheme.F(11f)
			};
			Controls.Add(_loading);
			_retry=new System.Windows.Forms.Timer{Interval=1200};
			_retry.Tick+=delegate{
				_retry.Stop();
				try{if(_coreReady)_web.CoreWebView2.Navigate(ConsoleUrl30());}catch{}
			};
			_backgroundTrim30=new System.Windows.Forms.Timer{Interval=120000};
			_backgroundTrim30.Tick+=delegate{
				if(!Visible||WindowState==FormWindowState.Minimized)Util.TrimMemory();
			};
			_backgroundTrim30.Start();
			FormClosed+=delegate{
				try{
					if(_backgroundTrim30!=null){_backgroundTrim30.Stop();_backgroundTrim30.Dispose();}
				}catch{}
			};
			FormClosing+=delegate(object s,FormClosingEventArgs e){
				if(!_host.QuitRequested30&&e.CloseReason==CloseReason.UserClosing)
				{
					e.Cancel=true;
					Hide();
					_host.NotifyWebConsoleHidden30();
				}
			};
		}

		        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern short GetAsyncKeyState(int code);
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern IntPtr WindowFromPoint(System.Drawing.Point p);
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern IntPtr GetAncestor(IntPtr h,uint flag);
        [System.Runtime.InteropServices.DllImport("user32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)]
        static extern int GetClassName(IntPtr h,StringBuilder name,int max);
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern IntPtr GetDesktopWindow();
        static string Class6(IntPtr h){
            var name=new StringBuilder(128);GetClassName(h,name,128);return name.ToString();
        }
        static string Destination4(System.Drawing.Point p){
            var hit=WindowFromPoint(p);
            var hwnd=GetAncestor(hit,2);
            var cls=Class6(hwnd);
            bool desktop=cls=="WorkerW"||cls=="Progman"||hit==GetDesktopWindow();
            if(!desktop&&cls!="CabinetWClass"&&cls!="ExploreWClass")return "";
            var roots=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string label=null;bool list=false,tree=false;
            try{
                var el=System.Windows.Automation.AutomationElement.FromPoint(new System.Windows.Point(p.X,p.Y));
                for(var cur=el;cur!=null;cur=System.Windows.Automation.TreeWalker.RawViewWalker.GetParent(cur)){
                    var item=cur.Current;var t=item.ControlType;
                    if(t==System.Windows.Automation.ControlType.TreeItem){tree=true;label=item.Name;break;}
                    if(t==System.Windows.Automation.ControlType.ListItem||t==System.Windows.Automation.ControlType.DataItem)label=item.Name;
                    if(t==System.Windows.Automation.ControlType.List||t==System.Windows.Automation.ControlType.DataGrid||item.ClassName=="SHELLDLL_DefView"||item.ClassName=="UIItemsView"||item.AutomationId=="FolderView"){list=true;break;}
                    if(t==System.Windows.Automation.ControlType.Window)break;
                }
            }catch{}
            string desk=Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            if(desktop){roots.Add(desk);}
            else if(tree){
                if(label=="桌面"||label=="Desktop")return desk;
                var match=Regex.Match(label??"", @"\(([A-Za-z]:)\)$");
                if(match.Success)return match.Groups[1].Value+"\\";
                return "";
            }else{
                if(!list&&Class6(hit)!="DirectUIHWND"&&Class6(hit)!="SysListView32"&&Class6(hit)!="SHELLDLL_DefView")return "";
                dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
                foreach(dynamic w in shell.Windows()){
                    try{
                        if(Convert.ToInt64(w.HWND)!=hwnd.ToInt64())continue;
                        string dir=null;
                        try{Uri uri;if(Uri.TryCreate((string)w.LocationURL,UriKind.Absolute,out uri)&&uri.IsFile)dir=uri.LocalPath;}catch{}
                        if(String.IsNullOrEmpty(dir))try{dir=(string)w.Document.Folder.Self.Path;}catch{}
                        if(!String.IsNullOrEmpty(dir)&&Path.IsPathRooted(dir))roots.Add(dir);
                    }catch{}
                }
                if(roots.Count!=1){
                    try{
                        var window=System.Windows.Automation.AutomationElement.FromHandle(hwnd);
                        var bars=window.FindAll(System.Windows.Automation.TreeScope.Descendants,new System.Windows.Automation.PropertyCondition(System.Windows.Automation.AutomationElement.ControlTypeProperty,System.Windows.Automation.ControlType.ToolBar));
                        foreach(System.Windows.Automation.AutomationElement bar in bars){
                            var n=bar.Current.Name??"";
                            var path=Regex.Match(n,@"^(?:(?:地址|Address)\s*[:：]\s*)?([A-Za-z]:\\.*)$",RegexOptions.IgnoreCase);
                            if(path.Success&&Directory.Exists(path.Groups[1].Value)){roots.Clear();roots.Add(path.Groups[1].Value);break;}
                        }
                    }catch{}
                }
            }
            if(roots.Count!=1)return "";
            string root=roots.First();
            if(!String.IsNullOrEmpty(label)){
                var drive=Regex.Match(label,@"\(([A-Za-z]:)\)$");
                if(Path.GetFileName(label)!=label||label=="."||label=="..")return "";
                string sub=Path.Combine(root,label);
                if(Directory.Exists(sub))root=sub;
                else if(drive.Success&&!desktop)root=drive.Groups[1].Value+"\\";
                else if(!File.Exists(sub))return "";
            }
            return Lan.LocalPath(root)&&Directory.Exists(root)?root:"";
        }
        System.Windows.Forms.Timer tracker6;
        System.Drawing.Point? released6;
        void Arm6(){
            GetAsyncKeyState(27);released6=null;
            if(tracker6==null){
                tracker6=new System.Windows.Forms.Timer{Interval=12};
                tracker6.Tick+=delegate{if((GetAsyncKeyState(1)&0x8000)==0){released6=CursorPosition6();tracker6.Stop();}};
                FormClosed+=delegate{tracker6.Dispose();};
            }
            tracker6.Start();
        }
        static System.Drawing.Point CursorPosition6(){return System.Windows.Forms.Cursor.Position;}
        void Resolve4(){
            if(tracker6!=null)tracker6.Stop();var p=released6??CursorPosition6();released6=null;
            bool cancel=Bounds.Contains(p)||Control.MouseButtons!=MouseButtons.None||(GetAsyncKeyState(27)&0x8001)!=0;
            var worker=new System.Threading.Thread(delegate(){
                string path="";
                if(!cancel)try{path=Destination4(p);}catch{}
                try{BeginInvoke((Action)delegate{
                    _web.CoreWebView2.PostWebMessageAsJson("{\"type\":\"destination4\",\"cancel\":"+(cancel?"true":"false")+",\"path\":"+MiniJson.Q(path)+"}");
                });}catch{}
            });
            worker.IsBackground=true;worker.SetApartmentState(System.Threading.ApartmentState.STA);worker.Start();
        }

        private string ConsoleUrl30()
		{
			return _host.ConsoleOrigin28+_host.Port30+"/files/?ui=334";
		}

		public void ShowConsole()
		{
			Show();
			if(WindowState==FormWindowState.Minimized)WindowState=FormWindowState.Normal;
			Activate();
			try{BringToFront();}catch{}
		}

		protected override void OnVisibleChanged(EventArgs e)
		{
			base.OnVisibleChanged(e);
			if(Visible)ResumeWebMemory30();
			else SuspendWebMemory30();
		}

		protected override void OnResize(EventArgs e)
		{
			base.OnResize(e);
			if(WindowState==FormWindowState.Minimized)SuspendWebMemory30();
			else if(Visible)ResumeWebMemory30();
		}

		private static bool IsLanCertificateUri30(string raw)
		{
			Uri uri=null;
			if(string.IsNullOrEmpty(raw)||!Uri.TryCreate(raw,UriKind.Absolute,out uri)||!string.Equals(uri.Scheme,"https",StringComparison.OrdinalIgnoreCase))return false;
			string host=uri.Host??"";
			if(host=="localhost"||host.EndsWith(".local",StringComparison.OrdinalIgnoreCase))return true;
			System.Net.IPAddress ip=null;
			if(!System.Net.IPAddress.TryParse(host,out ip))return false;
			if(System.Net.IPAddress.IsLoopback(ip))return true;
			byte[] b=ip.GetAddressBytes();
			if(b.Length==4)
			{
				return b[0]==10||(b[0]==172&&b[1]>=16&&b[1]<=31)||(b[0]==192&&b[1]==168)||(b[0]==169&&b[1]==254);
			}
			if(b.Length==16)
			{
				return b[0]==0xfc||b[0]==0xfd||(b[0]==0xfe&&(b[1]&0xc0)==0x80);
			}
			return false;
		}

		private void SuspendWebMemory30()
		{
			if(!_coreReady||_web==null||_web.IsDisposed)return;
			try
			{
				var core=_web.CoreWebView2;
				if(core==null)return;
				core.MemoryUsageTargetLevel=Microsoft.Web.WebView2.Core.CoreWebView2MemoryUsageTargetLevel.Low;
                // Keep chat polling alive while the console is in the tray.
				Util.TrimMemory();
			}
			catch{}
		}

		private void ResumeWebMemory30()
		{
			if(!_coreReady||_web==null||_web.IsDisposed)return;
			try
			{
				var core=_web.CoreWebView2;
				if(core==null)return;
				
				core.MemoryUsageTargetLevel=Microsoft.Web.WebView2.Core.CoreWebView2MemoryUsageTargetLevel.Normal;
			}
			catch{}
		}

		private static byte[] ChatNotifyWav29()
		{
			const int sampleRate = 44100;
			double duration = 0.52;
			int count = (int)(sampleRate * duration);
			using (MemoryStream ms = new MemoryStream(44 + count * 2))
			using (BinaryWriter w = new BinaryWriter(ms))
			{
				int dataBytes = count * 2;
				w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + dataBytes); w.Write(Encoding.ASCII.GetBytes("WAVE"));
				w.Write(Encoding.ASCII.GetBytes("fmt ")); w.Write(16); w.Write((short)1); w.Write((short)1);
				w.Write(sampleRate); w.Write(sampleRate * 2); w.Write((short)2); w.Write((short)16);
				w.Write(Encoding.ASCII.GetBytes("data")); w.Write(dataBytes);
				double[][] notes = new double[][] { new double[] { 659.25, 0.0, 0.42, 0.055 }, new double[] { 987.77, 0.075, 0.42, 0.040 } };
				for (int i = 0; i < count; i++)
				{
					double t = (double)i / sampleRate;
					double sample = 0;
					foreach (double[] n in notes)
					{
						double start = n[1], len = n[2], peak = n[3];
						if (t < start || t > start + len) continue;
						double local = t - start;
						double attack = Math.Min(1, local / 0.018);
						double decay = Math.Exp(-3.2 * Math.Max(0, local - 0.018) / len);
						sample += Math.Sin(2 * Math.PI * n[0] * local) * peak * attack * decay;
					}
					short value = (short)Math.Max(-32768, Math.Min(32767, sample * 32767));
					w.Write(value);
				}
				w.Flush();
				return ms.ToArray();
			}
		}

		private static void PlayChatSound29()
		{
			byte[] wav = ChatNotifyWav29();
			System.Threading.Tasks.Task.Run(delegate
			{
				try
				{
					using (MemoryStream ms = new MemoryStream(wav))
					using (System.Media.SoundPlayer player = new System.Media.SoundPlayer(ms))
						player.PlaySync();
				}
				catch { }
			});
		}

		protected override async void OnLoad(EventArgs e)
		{
			base.OnLoad(e);
			await InitWebView30();
		}

		internal async Task InitWebView30()
        {
            if(initializing28 || _coreReady)return;
            initializing28=true;
			try
			{
				Program.PreloadWebViewNative30();
				string dataDir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"XunDrop","WebView30");
				Directory.CreateDirectory(dataDir);
				var env=await Microsoft.Web.WebView2.Core.CoreWebView2Environment.CreateAsync(null,dataDir);
				_web=new Microsoft.Web.WebView2.WinForms.WebView2{Dock=DockStyle.Fill};
				Controls.Add(_web);
				_web.BringToFront();
				var webHandle28=_web.Handle;
                await _web.EnsureCoreWebView2Async(env);
				_coreReady=true;
				_web.CoreWebView2.Settings.AreDefaultContextMenusEnabled=true;
				_web.CoreWebView2.Settings.IsStatusBarEnabled=false;
                _web.CoreWebView2.DownloadStarting += (sender,args)=>{args.Handled=true;};
                _web.CoreWebView2.IsDefaultDownloadDialogOpenChanged+=(sender,args)=>{if(_web.CoreWebView2.IsDefaultDownloadDialogOpen)_web.CoreWebView2.CloseDefaultDownloadDialog();};
                _web.CoreWebView2.WebMessageReceived+=(sender,args)=>{
                    Uri src;
                    if(!Uri.TryCreate(args.Source,UriKind.Absolute,out src)||!src.IsLoopback||src.Port!=_host.Port30||!src.AbsolutePath.StartsWith("/files/"))return;
                    if(args.WebMessageAsJson=="\"arm4\""){Arm6();return;}
                    if(args.WebMessageAsJson=="\"drop4\""){Resolve4();return;}
                    if(args.WebMessageAsJson!="\"chatPopup28\"")return;
                    if(!Visible||WindowState==FormWindowState.Minimized)_host.OpenWebConsole30();
                    PlayChatSound29();
                };
				try
				{
					_web.CoreWebView2.ServerCertificateErrorDetected+=delegate(object sender,Microsoft.Web.WebView2.Core.CoreWebView2ServerCertificateErrorDetectedEventArgs args)
					{
						if(args.RequestUri!=null&&IsLanCertificateUri30(args.RequestUri))
							args.Action=Microsoft.Web.WebView2.Core.CoreWebView2ServerCertificateErrorAction.AlwaysAllow;
					};
				}
				catch{}
				_web.NavigationCompleted+=delegate(object sender,Microsoft.Web.WebView2.Core.CoreWebView2NavigationCompletedEventArgs args)
				{
					if(args.IsSuccess)
					{
						_navTries=0;
						_retry.Stop();
						if(_loading!=null)_loading.Hide();
					}
					else if(_navTries++<40)
					{
						_retry.Start();
					}
					else
					{
						_loading.Text="本机共享服务启动超时，请检查端口或安全软件后重试。";
						_loading.Show();
					}
				};
				_web.CoreWebView2.Navigate(ConsoleUrl30());
			}
			catch(Exception ex)
			{
				try
				{
					File.WriteAllText(Path.Combine(Path.GetTempPath(),"xundrop-webview30-error.log"), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")+"\r\n"+ex);
				}
				catch{}
				try
				{
					_retry.Stop();
					_loading.Text="内嵌浏览器组件不可用，正在打开原生控制台…";
					if(Visible){ Hide();_host.FallbackNativeConsole30(); }
                    else initializing28=false;
				}
				catch{}
			}
		}
	}

	internal class MainForm : Form
	{
		private struct MARGINS
		{
			public int Left;

			public int Right;

			public int Top;

			public int Bottom;
		}

		private struct ACCENT_POLICY
		{
			public int AccentState;

			public int AccentFlags;

			public uint GradientColor;

			public int AnimationId;
		}

		private struct WINCOMPATTRDATA
		{
			public int Attribute;

			public IntPtr Data;

			public int SizeOfData;
		}

		private class WheelRedirect : IMessageFilter
		{
			public List<Control> Targets = new List<Control>();

			public bool PreFilterMessage(ref Message m)
			{
				if (m.Msg != 522)
				{
					return false;
				}
				Point position = Cursor.Position;
				for (Control control = Control.FromHandle(WindowFromPoint(position)); control != null; control = control.Parent)
				{
					foreach (Control target in Targets)
					{
						if (control == target)
						{
							m.HWnd = target.Handle;
							return false;
						}
					}
				}
				return false;
			}
		}

		private const int TitleH = 32;

		private const int HeadH = 60;

		private const int RowH = 92;

		private const int OpsH1 = 66;

		private const int OpsH2 = 106;

		private Config _cfg;

		private HttpServer _server;

		private HttpServer _tls;

		private Discovery _disco;

		private System.Windows.Forms.Timer _timer;

		private System.Windows.Forms.Timer _idleTrim;

		private Dot _statusDot;

		private Label _statusLbl;

		private Label _toastLbl;

		private Label _titleLbl;

		private Label _verLbl;

		private PictureBox _headIcon;

		private RoundedButton _toggleBtn;

		private RoundedButton _mountBtn;

		private RoundedButton _unmountBtn;

		private RoundedButton _openBtn;

		private RoundedButton _detectBtn;
        private RoundedButton _http277, _https277; private Label _protocolLabel;
        private Label _empty277;

		private RoundedButton _copyBtn;

		private RoundedButton _openLinkBtn;

		private RoundedButton _connectBtn;

		private RoundedButton _removeBtn;

		private RoundedButton _addFolderBtn;

		private RoundedButton _delFolderBtn;

		private RoundedButton _openFolderBtn;

		private RoundedButton _refreshBtn, _peerWeb;

		private RoundedButton _pwBtn;

		private ListBox _list;

		private ListBox _folderList;

		private Inset _listFrame;

		private Inset _folderFrame;

		private RoundedInput _addrBox;

		private RoundedInput _mipBox;

		private RoundedInput _pwBox;

		private ToggleSwitch _swAuto;

		private ToggleSwitch _swTop;

		private ToggleSwitch _swWrite;

		private Label _lblAuto;

		private Label _lblTop;

		private Label _lblWrite;

		private Card _cardHead;

		private Card _cardShare;

		private Card _cardAddr;

		private Card _cardPerm;

		private Card _cardDev;

		private Card _cardOps;

		private ChromeButton _btnMin;

		private ChromeButton _btnMax;

		private ChromeButton _btnClose;

		private List<PeerItem> _peers = new List<PeerItem>();

		private string _peerSig = "";

		internal int MountNonce30;
		internal string MountPhase30 = "idle";
		internal string MountMessage30 = "";
		internal string MountDetail30 = "";

		private int _shareRows = -1;

		private bool _idleMode;

		private volatile bool _quitRequested;

		private bool _maxed;

		private bool _animating;

		private Rectangle _restore;

		private NotifyIcon _tray;

		private bool _trayInit;

		private Font _fTitleBar;

		private Font _fTitleSub;

		private Font _fBig;

		private Font _fVer;

		private Bitmap _bgCache;

		private Size _bgSize;

		private System.Windows.Forms.Timer addressWatch;

		private bool checkingAddress;

		private int _peerFails;

		private WheelRedirect _wheelFilter;

		private RoundedButton _visitorButton;

		private volatile HttpServer domainServer;

		protected override CreateParams CreateParams
		{
			get
			{
				CreateParams createParams = base.CreateParams;
				createParams.Style |= 655360;
				createParams.ClassStyle |= 131072;
				return createParams;
			}
		}

		private string DomainSettings
		{
			get
			{
				return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LanDisk", "domain-v1.txt");
			}
		}

		[DllImport("dwmapi.dll")]
		private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

		[DllImport("dwmapi.dll")]
		private static extern int DwmExtendFrameIntoClientArea(IntPtr hwnd, ref MARGINS m);

		[DllImport("user32.dll")]
		private static extern bool SetWindowCompositionAttribute(IntPtr hwnd, ref WINCOMPATTRDATA data);

		private void ApplyGlass()
		{
			try
			{
				int value = 1;
				DwmSetWindowAttribute(base.Handle, 20, ref value, 4);
				int value2 = 2;
				DwmSetWindowAttribute(base.Handle, 33, ref value2, 4);
			}
			catch
			{
			}
		}

		private void EnsureBgCache()
		{
			if (_bgCache != null || base.Width <= 0 || base.Height <= 0)
			{
				return;
			}
			Bitmap bgCache = _bgCache;
			try
			{
				Bitmap bitmap = new Bitmap(384, 288);
				using (Graphics graphics = Graphics.FromImage(bitmap))
				{
					Rectangle rectangle = new Rectangle(0, 0, bitmap.Width, bitmap.Height);
					using (LinearGradientBrush brush = new LinearGradientBrush(rectangle, UiTheme.BgTop, UiTheme.BgBot, 118f))
					{
						graphics.FillRectangle(brush, rectangle);
					}
					DrawGlow(graphics, rectangle, new PointF((float)rectangle.Width * 0.08f, (float)rectangle.Height * -0.05f), (float)rectangle.Width * 0.7f, (float)rectangle.Height * 0.4f, Color.FromArgb(47, 59, 108, 246));
					DrawGlow(graphics, rectangle, new PointF((float)rectangle.Width * 0.98f, (float)rectangle.Height * 1.05f), (float)rectangle.Width * 0.58f, (float)rectangle.Height * 0.45f, Color.FromArgb(25, 86, 136, 240));
					DrawGlow(graphics, rectangle, new PointF((float)rectangle.Width * 0.62f, (float)rectangle.Height * 0.34f), (float)rectangle.Width * 0.44f, (float)rectangle.Height * 0.3f, Color.FromArgb(34, 52, 150, 246));
				}
				_bgCache = bitmap;
				_bgSize = new Size(base.Width, base.Height);
			}
			catch
			{
			}
			if (bgCache == null)
			{
				return;
			}
			try
			{
				bgCache.Dispose();
			}
			catch
			{
			}
		}

		protected override void OnPaintBackground(PaintEventArgs e)
		{
			Rectangle clientRectangle = base.ClientRectangle;
			if (clientRectangle.Width <= 0 || clientRectangle.Height <= 0)
			{
				return;
			}
			EnsureBgCache();
			if (_bgCache != null)
			{
				e.Graphics.DrawImage(_bgCache, clientRectangle);
				return;
			}
			using (LinearGradientBrush brush = new LinearGradientBrush(clientRectangle, UiTheme.BgTop, UiTheme.BgBot, 118f))
			{
				e.Graphics.FillRectangle(brush, clientRectangle);
			}
		}

		private void DrawGlow(Graphics g, Rectangle rc, PointF c, float rx, float ry, Color col)
		{
			if (rx <= 1f || ry <= 1f)
			{
				return;
			}
			using (GraphicsPath graphicsPath = new GraphicsPath())
			{
				graphicsPath.AddEllipse(c.X - rx, c.Y - ry, rx * 2f, ry * 2f);
				using (PathGradientBrush pathGradientBrush = new PathGradientBrush(graphicsPath))
				{
					pathGradientBrush.CenterColor = col;
					pathGradientBrush.SurroundColors = new Color[1] { Color.FromArgb(0, 0, 0, 0) };
					g.FillPath(pathGradientBrush, graphicsPath);
				}
			}
		}

		private Bitmap MakeAppIcon(int size)
		{
			Bitmap bitmap = new Bitmap(size, size);
			using (Graphics graphics = Graphics.FromImage(bitmap))
			{
				graphics.SmoothingMode = SmoothingMode.AntiAlias;
				Rectangle rectangle = new Rectangle(0, 0, size - 1, size - 1);
				using (GraphicsPath path = Rx.Round(rectangle, Math.Max(4, size * 7 / 22)))
				{
					using (LinearGradientBrush brush = new LinearGradientBrush(rectangle, Color.FromArgb(112, 154, 255), Color.FromArgb(59, 108, 246), 45f))
					{
						graphics.FillPath(brush, path);
					}
				}
				float num = (float)size * 5f / 22f;
				float num2 = (float)size * 5f / 22f;
				float num3 = (float)size * 12f / 22f;
				float num4 = (float)size * 4f / 22f;
				using (SolidBrush brush2 = new SolidBrush(Color.White))
				{
					graphics.FillEllipse(brush2, num, num, num2, num2);
				}
				using (SolidBrush brush3 = new SolidBrush(Color.FromArgb(190, 255, 255, 255)))
				{
					graphics.FillEllipse(brush3, num3, num3, num4, num4);
					return bitmap;
				}
			}
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			base.OnPaint(e);
			Graphics graphics = e.Graphics;
			graphics.SmoothingMode = SmoothingMode.AntiAlias;
			using (Pen pen = new Pen(Color.FromArgb(20, 255, 255, 255)))
			{
				graphics.DrawLine(pen, 14, 31, base.Width - 14, 31);
			}
			using (GraphicsPath path = Rx.Round(new Rectangle(0, 0, base.Width - 1, base.Height - 1), 14))
			{
				using (Pen pen2 = new Pen(Color.FromArgb(40, 255, 255, 255)))
				{
					graphics.DrawPath(pen2, path);
				}
			}
		}

		protected override void WndProc(ref Message m)
		{
			if (m.Msg == 132)
			{
				base.WndProc(ref m);
				if (!_maxed)
				{
					int num = m.LParam.ToInt32();
					Point p = new Point((short)(num & 0xFFFF), (short)((num >> 16) & 0xFFFF));
					Point point = PointToClient(p);
					int num2 = 7;
					bool flag = point.X <= num2;
					bool flag2 = point.X >= base.ClientSize.Width - num2 - 1;
					bool flag3 = point.Y <= num2;
					bool flag4 = point.Y >= base.ClientSize.Height - num2 - 1;
					if (flag3 && flag)
					{
						m.Result = (IntPtr)13;
					}
					else if (flag3 && flag2)
					{
						m.Result = (IntPtr)14;
					}
					else if (flag4 && flag)
					{
						m.Result = (IntPtr)16;
					}
					else if (flag4 && flag2)
					{
						m.Result = (IntPtr)17;
					}
					else if (flag)
					{
						m.Result = (IntPtr)10;
					}
					else if (flag2)
					{
						m.Result = (IntPtr)11;
					}
					else if (flag3)
					{
						m.Result = (IntPtr)12;
					}
					else if (flag4)
					{
						m.Result = (IntPtr)15;
					}
					else if (point.Y < 32)
					{
						m.Result = (IntPtr)2;
					}
				}
			}
			else if (m.Msg == 163)
			{
				ToggleMax();
			}
			else
			{
				base.WndProc(ref m);
			}
		}

		private void ApplyRound()
		{
			Region region = base.Region;
			if (_maxed)
			{
				base.Region = null;
			}
			else
			{
				base.Region = new Region(Rx.Round(new Rectangle(0, 0, base.Width, base.Height), 14));
			}
			if (region != null)
			{
				region.Dispose();
			}
		}

		private void AnimateMinimize()
		{
			if (_animating)
			{
				return;
			}
			_animating = true;
			Rectangle bounds = base.Bounds;
			if (bounds.Width < 40 || bounds.Height < 40)
			{
				_animating = false;
				base.WindowState = FormWindowState.Minimized;
				return;
			}
			Bitmap snap = CaptureForAnim(bounds.Size);
			MinimizeOverlay minimizeOverlay = null;
			try
			{
				Screen screen = Screen.FromControl(this);
				Rectangle workingArea = screen.WorkingArea;
				int num = Math.Max(56, bounds.Width / 7);
				int num2 = Math.Max(18, bounds.Height / 7);
				minimizeOverlay = new MinimizeOverlay(to: new Rectangle(workingArea.Left + workingArea.Width / 2 - num / 2, workingArea.Bottom - num2 / 2, num, num2), snap: snap, from: bounds, done: delegate
				{
					_animating = false;
					SetIdle(true);
					EnforceTopmost();
				});
				minimizeOverlay.Show();
				minimizeOverlay.Update();
				base.WindowState = FormWindowState.Minimized;
				minimizeOverlay.Play();
			}
			catch
			{
				_animating = false;
				try
				{
					if (minimizeOverlay != null)
					{
						minimizeOverlay.Close();
					}
				}
				catch
				{
				}
				try
				{
					base.WindowState = FormWindowState.Minimized;
				}
				catch
				{
				}
			}
		}

		[DllImport("user32.dll")]
		private static extern bool PrintWindow(IntPtr hwnd, IntPtr hdc, uint flags);

		private Bitmap CaptureForAnim(Size sz)
		{
			try
			{
				Bitmap bitmap = new Bitmap(Math.Max(1, sz.Width), Math.Max(1, sz.Height), PixelFormat.Format32bppArgb);
				using (Graphics graphics = Graphics.FromImage(bitmap))
				{
					IntPtr hdc = graphics.GetHdc();
					try
					{
						PrintWindow(base.Handle, hdc, 2u);
					}
					catch
					{
					}
					graphics.ReleaseHdc(hdc);
				}
				return bitmap;
			}
			catch
			{
				return null;
			}
		}

		private void ToggleMax()
		{
			if (_maxed)
			{
				base.Bounds = _restore;
				_maxed = false;
			}
			else
			{
				_restore = base.Bounds;
				Screen screen = Screen.FromControl(this);
				base.Bounds = screen.WorkingArea;
				_maxed = true;
			}
			ApplyRound();
			LayoutAll();
			Invalidate();
		}

		private void InitTray()
		{
			_tray = new NotifyIcon();
			_tray.Icon = base.Icon;
			_tray.Text = "熙俊快传 · XunDrop 3.0.2 Pro";
			ContextMenuStrip contextMenuStrip = new ContextMenuStrip();
			contextMenuStrip.Items.Add("打开熙俊快传", null, delegate
			{
				ShowMain();
			});
			contextMenuStrip.Items.Add("自定义图标…", null, delegate
			{
				ShowMain();
				ChooseIcon9();
			});
			contextMenuStrip.Items.Add("恢复默认图标", null, delegate
			{
				ChangeIcon9(null);
			});
			contextMenuStrip.Items.Add(new ToolStripSeparator());
			contextMenuStrip.Items.Add("退出（结束共享与传输）", null, delegate
			{
				_quitRequested = true;
				Close();
			});
			_tray.ContextMenuStrip = contextMenuStrip;
			_tray.DoubleClick += delegate
			{
				ShowMain();
			};
			_tray.Visible = true;
			_trayInit = true;
		}

		private Icon AppIcon()
		{
			try
			{
				using (Bitmap bitmap = Branding.Preview(64))
				{
					if (bitmap != null)
					{
						return Branding.FromBitmap(bitmap);
					}
				}
				Icon icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
				if (icon != null)
				{
					return icon;
				}
			}
			catch
			{
			}
			return MakeTrayIcon();
		}

		private Icon MakeTrayIcon()
		{
			using (Bitmap image = MakeAppIcon(32))
			{
				return Branding.FromBitmap(image);
			}
		}

		private WebConsoleForm30 _webConsole30;

		internal bool QuitRequested30 { get { return _quitRequested; } }

		internal int Port30 { get { return _server==null?8422:_server.Port; } }
        internal string ConsoleOrigin28 {get{return (_server!=null&&!_server.Tls?"http":"https")+"://127.0.0.1:";}}

		internal void OpenWebConsole30(bool tray28=false)
        {
			if(_webConsole30==null||_webConsole30.IsDisposed)
			{
				_webConsole30=new WebConsoleForm30(this);
				_webConsole30.FormClosed+=delegate{_webConsole30=null;};
			}
			if(tray28){
                var handle28=_webConsole30.Handle;
                var warm28=_webConsole30.InitWebView30();
                return;
            }
            SetIdle(false);
            _webConsole30.ShowConsole();
			ShowInTaskbar=false;
			Hide();
		}

		internal void FallbackNativeConsole30()
		{
			ShowNativeAdvanced30();
		}

		internal void ShowNativeAdvanced30()
		{
			SetIdle(false);
			ShowInTaskbar=true;
			Show();
			if(base.WindowState==FormWindowState.Minimized)base.WindowState=FormWindowState.Normal;
			Activate();
			RefreshState();
			RefreshPeers();
		}

		internal void NotifyWebConsoleHidden30()
		{
			SetIdle(true);
			if(_trayInit)_tray.ShowBalloonTip(2500,"熙俊快传仍在运行","控制台已收起，共享和文件传输不会中断。双击托盘图标可重新打开界面；右键托盘图标可退出。",ToolTipIcon.Info);
		}

		private void ShowMain()
		{
            SetIdle(false);
            if(_server==null || !_server.IsListening30){Toast("服务正在启动，请稍后重试");return;}
            OpenWebConsole30();
		}

		public MainForm(bool reconnect)
		{
			Branding.Load();
			_cfg = Config.Load();
			try
			{
				_cfg.Visitors.Load(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "LanDisk", "visitors10.json"));
			}
			catch
			{
				_cfg.Running = false;
				base.Shown += delegate
				{
					StartupNotice("访客设置读取失败，已暂停共享。请检查 LanDisk 目录下的 visitors10.json。");
				};
			}
			Text = "熙俊快传 · XunDrop 3.0.2 Pro";
			base.FormBorderStyle = FormBorderStyle.None;
			BackColor = UiTheme.BgBot;
			DoubleBuffered = true;
			SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
			MinimumSize = new Size(620, 660);
			base.Size = new Size(820, 760);
			base.StartPosition = FormStartPosition.CenterScreen;
			Font = UiTheme.F(9f);
			_fTitleBar = UiTheme.FB(11.5f);
			_fTitleSub = UiTheme.F(8.4f);
			_fBig = UiTheme.FB(16f);
			_fVer = UiTheme.FB(8.4f);
			try
			{
				base.Icon = AppIcon();
			}
			catch
			{
			}
			base.FormClosing += OnClosing;
			base.HandleCreated += delegate
			{
				ApplyGlass();
				ApplyRound();
			};
			InitTray();
			base.Tag = this;
			BuildUI();
			_server = new HttpServer();
			_server.Cfg = _cfg;
			_server.Ui = this;
			base.Tag = _server;
			_server.Tls = true;
			_tls = _server;
			_swTop.Checked = _cfg.Topmost;
			base.TopMost = _cfg.Topmost;
            if(!reconnect && Autostart.IsSet()){string err28;if(!Autostart.Set(true,out err28)) StartupNotice(err28);}
			_swAuto.Checked = Autostart.IsSet();
			RefreshState();
			_timer = new System.Windows.Forms.Timer();
			_timer.Interval = 2000;
			_timer.Tick += delegate
			{
                RefreshDrives272();
				RefreshPeers();
				RefreshVisitorButton();
				EnforceTopmost();
			};
			_timer.Start();
			if (reconnect)
			{
				return;
			}
			base.Shown += delegate
			{
				Hide();
				BeginInvoke((MethodInvoker)delegate
				{
					StartupInit();
					StartMountWatch();
					System.Windows.Forms.Timer open30=new System.Windows.Forms.Timer{Interval=900};
					int tries30=0;
					open30.Tick+=delegate{
						tries30++;
						if(tries30>40){open30.Stop();open30.Dispose();FallbackNativeConsole30();return;}
						try{
							if(_server!=null&&_server.IsListening30){
								open30.Stop();open30.Dispose();
								OpenWebConsole30();
							}
						}catch{}
					};
					open30.Start();
				});
			};
		}

		internal void StartInTray()
		{
			IntPtr handle = base.Handle;
			SetIdle(true);
			BeginInvoke((MethodInvoker)delegate
			{
				StartupInit(true);
				AutoReconnect();
				StartMountWatch();
			});
		}

		private void StartupNotice(string message)
		{
			if (!base.Visible && _trayInit)
			{
				_tray.ShowBalloonTip(4500, "熙俊快传", message, ToolTipIcon.Warning);
			}
			else
			{
				MessageBox.Show(message, "熙俊快传", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
			}
		}

		
        GuestLink webGuest;
        int handlingGuest;
        void GuestAction(Uri host,string path,bool download){
            if(Interlocked.CompareExchange(ref handlingGuest,1,0)!=0)return;
            InvokeIfRequired(delegate{
                bool guestDownloading=false;
                try{
                    if(Disk272.Closing)return;
                    ShowMain();
                    string title=download?"下载原文件夹":"挂载共享目录";
                    if(MessageBox.Show(this,host.GetLeftPart(UriPartial.Authority)+"\n/"+path+"\n\n"+(download?"将整个文件夹保存到这台电脑？请只接收来自可信主机的文件。":"将此目录挂载为本机网络驱动器？")+(host.Scheme=="http"?"\n此连接使用明文 HTTP。":""),title,MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
                    if(!download){ElevatedWebMount276(host,path);return;}
                    using(var pick=new FolderBrowserDialog{Description="选择保存位置 · "+path.Split('/').Last(),ShowNewFolderButton=true}){
                        if(pick.ShowDialog(this)!=DialogResult.OK)return;
                        var parent=pick.SelectedPath;
                        Toast("正在下载 "+path);
                        guestDownloading=true;Task.Run(delegate{
                            try{ReceiveDirectory(host,path,parent);}
                            catch(Exception e){InvokeIfRequired(delegate{MessageBox.Show(this,e.Message,"文件夹未下载完成",MessageBoxButtons.OK,MessageBoxIcon.Warning);});}
                            finally{Interlocked.Exchange(ref handlingGuest,0);}
                        });
                        return;
                    }
                }finally{if(!download||!guestDownloading)Interlocked.Exchange(ref handlingGuest,0);}
            });
        }
        void ElevatedWebMount276(Uri host,string path){
            string encoded;
            try{encoded=BuildWebMountScript276(host,path);}
            catch(Exception ex){Toast("无法生成挂载命令："+ex.Message);return;}
            InvokeIfRequired(delegate{
                try{
                    var psi=new ProcessStartInfo{
                        FileName=Path.Combine(Environment.SystemDirectory,"cmd.exe"),
                        Arguments="/k powershell -NoProfile -ExecutionPolicy Bypass -EncodedCommand "+encoded,
                        UseShellExecute=true,
                        Verb="runas",
                        WindowStyle=ProcessWindowStyle.Normal
                    };
                    Process.Start(psi);
                    Toast("请在管理员终端和 UAC 窗口中确认挂载");
                }
                catch(System.ComponentModel.Win32Exception ex){
                    Toast(ex.NativeErrorCode==1223?"已取消管理员授权，未完成挂载":"无法打开管理员终端："+ex.Message);
                }
                catch(Exception ex){Toast("无法打开管理员终端："+ex.Message);}
            });
        }

        static string BuildWebMountScript276(Uri host,string path){
            string rel=GuestFolder.Encode(path??"").Replace("'","%27");
            string url=host.Scheme+"://"+host.Host+":"+host.Port+"/mnt/"+rel+"/";
            string safeUrl=url.Replace("'","''");
            string script=@"[Console]::OutputEncoding=[System.Text.Encoding]::UTF8
$ErrorActionPreference='Continue'
$u='"+safeUrl+@"'
Write-Host 'XunDrop WebDAV mount' -ForegroundColor Cyan
if($u.StartsWith('https://',[StringComparison]::OrdinalIgnoreCase)){
 try{
  $uri=[Uri]$u
  $tcp=New-Object Net.Sockets.TcpClient($uri.Host,$uri.Port)
  $cb=[System.Net.Security.RemoteCertificateValidationCallback]{$true}
  $ssl=New-Object Net.Security.SslStream($tcp.GetStream(),$false,$cb)
  $ssl.AuthenticateAsClient($uri.Host)
  $cert=New-Object Security.Cryptography.X509Certificates.X509Certificate2($ssl.RemoteCertificate)
  $store=New-Object Security.Cryptography.X509Certificates.X509Store('Root','CurrentUser')
  $store.Open('ReadWrite');$store.Add($cert);$store.Close()
  $ssl.Close();$tcp.Close()
  Write-Host '[OK] certificate trusted for current user' -ForegroundColor Green
 }catch{Write-Host '[WARN] certificate import failed:' $_.Exception.Message -ForegroundColor Yellow}
}
try{Start-Service WebClient -ErrorAction Stop;Write-Host '[OK] WebClient started' -ForegroundColor Green}
catch{sc.exe start WebClient | Out-Host}
$drive=$null
foreach($c in 'ZYXWVUTSRQPONMLKJIHGFED'.ToCharArray()){
 $candidate=$c+':'
 if(-not (Test-Path $candidate)){$drive=$candidate;break}
}
if(-not $drive){Write-Host '[ERROR] no free drive letter' -ForegroundColor Red;exit 1}
Write-Host ('Mapping '+$u+' -> '+$drive) -ForegroundColor Cyan
net use $drive $u /user:guest /persistent:no
if($LASTEXITCODE -eq 0){
 Write-Host '[OK] mounted at '$drive -ForegroundColor Green
 Start-Process explorer.exe -ArgumentList ($drive+'\')
}else{
 Write-Host '[FAILED] net use exit code '$LASTEXITCODE -ForegroundColor Red
 Write-Host 'If a credential dialog did not appear, run in this window:' -ForegroundColor Yellow
 Write-Host ('net use '+$drive+' '+$u+' /user:guest') -ForegroundColor Yellow
}
";
            return Convert.ToBase64String(Encoding.Unicode.GetBytes(script));
        }

        void ReceiveDirectory(Uri host,string path,string parent){
            var folder=new GuestFolder(host);
            XmlDocument root=null;
            for(int attempt=0;attempt<4&&root==null;attempt++){
                try{root=folder.List(path);}
                catch(WebException ex){
                    var res=ex.Response as HttpWebResponse;
                    var code=res==null?0:(int)res.StatusCode;
                    if(res!=null)res.Dispose();
                    if(code==401){
                        bool ok=false;string user="",pw="";bool remember=false;
                        InvokeSync(delegate{ok=AskPeerCredential(host.Host,host.Port,"",out user,out pw,out remember);});
                        if(!ok)return;
                        folder.Auth=MountManager.BasicAuth(user,pw);continue;
                    }
                    var fp=Lan.Pending(host.Host,host.Port);
                    if(host.Scheme=="https"&&ex.Status==WebExceptionStatus.TrustFailure&&fp!=null){
                        bool ok=false;
                        InvokeSync(delegate{ok=MessageBox.Show(this,"请在主机上核对 "+host.Authority+" 的证书指纹。\n\n"+fp+"\n\n仅在完全一致时确认本次信任。","核对证书",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)==DialogResult.Yes;});
                        if(!ok||!Lan.ConfirmPeer(host.Host,host.Port,fp))return;continue;
                    }
                    throw;
                }
            }
            if(root==null)throw new IOException("没有通过主机身份验证");
            var dest=folder.Save(path,parent,root);
            InvokeIfRequired(delegate{MessageBox.Show(this,"已保存 "+folder.Count+" 个文件\n"+dest,"下载完成",MessageBoxButtons.OK,MessageBoxIcon.Information);});
        }
private void StartupInit(bool tray28=false)
		{
			Task.Factory.StartNew(delegate
			{
				bool ok = false;
				string problem = "8422 及相邻端口均被占用";
				try
				{
					_server.Cert = Tls.GetCert();
					ok = _server.Start(8422); webGuest=new GuestLink(GuestAction);webGuest.Start();
				}
				catch (Exception ex)
				{
					problem = "无法初始化 HTTPS 证书：" + ex.Message;
				}
				bool fw = false;
				try
				{
					fw = Util.EnsureFirewallRules();
				}
				catch
				{
				}
				Discovery d = null;
				try
				{
					if (ok)
					{
						d = new Discovery(_cfg,_server.Port);
						d.AdvertisePort = _server.Port;d.Plain276=!_server.Tls;d.PokeNow();
					}
				}
				catch
				{
				}
				InvokeIfRequired(delegate
				{
					if (!ok)
					{
						StartupNotice(problem + "，共享服务未启动。");
					}
					if (!fw)
					{
						Toast("防火墙未放行：如弹出“是否允许访问网络”请点“允许”并仅勾选专用网络，否则其他设备搜不到本机");
					}
					if (ok)
					{
						RestoreDomain();
						WatchAddress();
                        if(tray28 && _webConsole30==null)OpenWebConsole30(true);
					}
					if (d != null)
					{
						_disco = d;
						d.Idle = _idleMode;
					}
					RefreshState();
					RefreshPeers();
				});
			});
		}

		private void WatchAddress()
		{
			addressWatch = new System.Windows.Forms.Timer
			{
				Interval = 15000
			};
			addressWatch.Tick += async delegate
			{
				if (checkingAddress || !_detectBtn.Enabled)
				{
					return;
				}
				checkingAddress = true;
				try
				{
					string ip = await Task.Run(() => Util.LocalIP(true));
					if (!base.IsDisposed && !base.Disposing && (ip != Tls.CertificateIp || _server.Cert.NotAfter <= DateTime.Now.AddDays(10.0)))
					{
						X509Certificate2 cert = await Task.Run(() => Tls.GetCert());
						if (!base.IsDisposed && !base.Disposing)
						{
							_server.Cert = cert;
							ShowAddress(Tls.CertificateIp);
							if (_disco != null)
							{
								_disco.UpdateAddress(Tls.CertificateIp);
							}
						}
					}
				}
				catch
				{
					if (base.Visible)
					{
						Toast("HTTPS 地址更新失败，请重新检测 IP");
					}
				}
				finally
				{
					checkingAddress = false;
				}
			};
			addressWatch.Start();
		}

		private void AutoReconnect()
		{
			if (string.IsNullOrEmpty(_cfg.LastIp))
			{
				return;
			}
			Task.Factory.StartNew(delegate
			{
				Thread.Sleep(600);
				string key = _cfg.LastIp + ":" + _cfg.LastPort;
				string value;
				string peerAuth = (_cfg.PeerPw.TryGetValue(key, out value) ? MountManager.BasicAuth("guest", value) : null);
				MountManager.Result r = MountManager.Mount(_cfg.LastIp, _cfg.LastPort, _cfg, peerAuth);
				InvokeIfRequired(delegate
				{
					Toast((r.Ok ? "自动重连：" : "自动重连失败：") + (r.Ok ? r.Message : r.Detail));
					RefreshState();
					RefreshPeers();
				});
			});
		}

		private void StartMountWatch()
		{
			Thread thread = new Thread((ThreadStart)delegate
			{
				while (true)
				{
					Thread.Sleep(3000);
                    if(Disk272.Closing)return;
					try
					{
                        if(Disk272.Count>0)Disk272.Check(_cfg,_server!=null&&_server.Running);
						List<string> list;
						lock (MountManager.Drives)
						{
							list = new List<string>(MountManager.Drives);
						}
						if (list.Count == 0 || string.IsNullOrEmpty(_cfg.LastIp))
						{
							_peerFails = 0;
						}
						else
						{
							bool flag = false;
							try
							{
								HttpWebRequest httpWebRequest = Lan.State(_cfg.LastIp, _cfg.LastPort,MountManager.Proxy!=null&&MountManager.Proxy.Plain276);
								httpWebRequest.Timeout = 2000;
								httpWebRequest.ReadWriteTimeout = 2000;
								using (var resp=httpWebRequest.GetResponse())
                                using (var reader=new StreamReader(resp.GetResponseStream())){
                                    var state=MiniJson.Parse(reader.ReadToEnd()) as Dictionary<string,object>;
                                    object live;
                                    object shareNameValue=null;
                                    object sharePathValue=null;
                                    string remoteShareName="";
                                    string remoteSharePath="";
                                    if(state!=null){
                                        state.TryGetValue("shareName",out shareNameValue);
                                        state.TryGetValue("share",out sharePathValue);
                                        remoteShareName=shareNameValue==null?"":shareNameValue.ToString().Trim();
                                        remoteSharePath=sharePathValue==null?"":sharePathValue.ToString().Trim();
                                    }
                                    flag=state!=null
                                        &&state.TryGetValue("running",out live)&&true.Equals(live)
                                        &&(remoteShareName.Length>0||remoteSharePath.Length>0);
                                }
							}
							catch
							{
							}
							if (flag)
							{
								_peerFails = 0;
							}
							else
							{
								_peerFails++;
								if (_peerFails >= 2)
								{
									_peerFails = 0;
									var disconnected=MountManager.UnmountAll(true,true);
									InvokeIfRequired(delegate
									{
										Toast("对方设备已离线 · "+disconnected);
										RefreshState();
									});
								}
							}
						}
					}
					catch
					{
					}
				}
			});
			thread.IsBackground = true;
			thread.Start();
		}

		private void BuildUI()
		{
			_btnMin = new ChromeButton(0);
			_btnMax = new ChromeButton(1);
			_btnClose = new ChromeButton(2);
			_btnMin.Click += delegate
			{
				base.WindowState = FormWindowState.Minimized;
			};
			_btnMax.Click += delegate
			{
				ToggleMax();
			};
			_btnClose.Click += delegate
			{
				Close();
			};
			base.Controls.Add(_btnMin);
			base.Controls.Add(_btnMax);
			base.Controls.Add(_btnClose);
			_cardHead = new Card("");
			base.Controls.Add(_cardHead);
			_headIcon = new PictureBox();
			_headIcon.Size = new Size(36, 36);
			_headIcon.Location = new Point(16, 12);
			_headIcon.BackColor = Color.Transparent;
			_headIcon.Cursor = Cursors.Hand;
			_headIcon.AccessibleName = "自定义图标";
			_headIcon.ContextMenuStrip = IconOptions();
			_headIcon.Click += delegate
			{
				_headIcon.ContextMenuStrip.Show(_headIcon, 0, _headIcon.Height);
			};
			_headIcon.Image = HeaderLogo();
			_headIcon.SizeMode = PictureBoxSizeMode.Zoom;
			_cardHead.Controls.Add(_headIcon);
			_titleLbl = new Label();
			_titleLbl.Text = "熙俊快传";
			_titleLbl.Font = _fBig;
			_titleLbl.ForeColor = UiTheme.Text;
			_titleLbl.BackColor = Color.Transparent;
			_titleLbl.TextAlign = ContentAlignment.MiddleLeft;
			Size size = TextRenderer.MeasureText("熙俊快传", _fBig);
			_titleLbl.SetBounds(62, 15, size.Width + 6, 30);
			_cardHead.Controls.Add(_titleLbl);
			_verLbl = new Label();
			_verLbl.Text = "3.0.2 Pro";
			_verLbl.Cursor = Cursors.Hand;
			_verLbl.Click += delegate
			{
				_headIcon.ContextMenuStrip.Show(_verLbl, 0, _verLbl.Height);
			};
			_verLbl.Font = UiTheme.FB(8.6f);
			_verLbl.ForeColor = Color.FromArgb(150, 176, 255);
			_verLbl.BackColor = Color.Transparent;
			_verLbl.AutoSize = true;
			_verLbl.Location = new Point(62 + size.Width + 10, 30 - _verLbl.Height / 2);
			_cardHead.Controls.Add(_verLbl);
			_verLbl.BringToFront();
			_statusDot = new Dot();
			_statusDot.Size = new Size(9, 9);
			_cardHead.Controls.Add(_statusDot);
			_statusLbl = new Label();
			_statusLbl.Text = "共享已关闭";
			_statusLbl.Font = UiTheme.FB(9.8f);
			_statusLbl.ForeColor = UiTheme.Text;
			_statusLbl.BackColor = Color.Transparent;
			_statusLbl.TextAlign = ContentAlignment.MiddleLeft;
			_cardHead.Controls.Add(_statusLbl);
			_toggleBtn = new RoundedButton();
			_toggleBtn.Text = "启动共享";
			_toggleBtn.Size = new Size(118, 38);
			_toggleBtn.Click += delegate
			{
				ToggleShare();
			};
			_cardHead.Controls.Add(_toggleBtn);
			_cardShare = new Card("共享文件夹");
			base.Controls.Add(_cardShare);
			_folderFrame = new Inset();
			_cardShare.Controls.Add(_folderFrame);
			_folderList = new ListBox();
			_folderList.BorderStyle = BorderStyle.None;
			_folderList.BackColor = UiTheme.RowBg;
			_folderList.DrawMode = DrawMode.OwnerDrawFixed;
			_folderList.ForeColor = UiTheme.Text;
			_folderList.Font = UiTheme.F(9f);
			_folderList.ItemHeight = 32;
			_folderList.IntegralHeight = false;
			_folderList.DrawMode = DrawMode.OwnerDrawFixed;
			_folderList.DrawItem += DrawFolder;
			_folderFrame.Controls.Add(_folderList);
			_addFolderBtn = new RoundedButton();
			_addFolderBtn.Text = "添加目录";
			_addFolderBtn.Font = UiTheme.FB(9f);
			_addFolderBtn.Size = new Size(96, 36);
			_addFolderBtn.Click += delegate
			{
				AddFolder();
			};
			_cardShare.Controls.Add(_addFolderBtn);
			_delFolderBtn = new RoundedButton();
			_delFolderBtn.Text = "移除所选";
			_delFolderBtn.Font = UiTheme.FB(9f);
			_delFolderBtn.Fill = UiTheme.DangerBg;
			_delFolderBtn.FillHover = UiTheme.DangerHover;
			_delFolderBtn.TextColor = UiTheme.Danger;
			_delFolderBtn.Size = new Size(96, 36);
			_delFolderBtn.Click += delegate
			{
				RemoveFolder();
			};
			_cardShare.Controls.Add(_delFolderBtn);
			_openFolderBtn = new RoundedButton();
			_openFolderBtn.Text = "打开文件夹";
			_openFolderBtn.Font = UiTheme.FB(9f);
			_openFolderBtn.Fill = UiTheme.Ghost;
			_openFolderBtn.FillHover = UiTheme.GhostHover;
			_openFolderBtn.Size = new Size(96, 30);
			_openFolderBtn.Click += delegate
			{
				OpenFolder();
			};
			_cardShare.Controls.Add(_openFolderBtn);
			_cardAddr = new Card("共享链接");
			base.Controls.Add(_cardAddr);
			_addrBox = new RoundedInput(true);
			_cardAddr.Controls.Add(_addrBox);
			ContextMenuStrip contextMenuStrip = new ContextMenuStrip();
			_protocolLabel=new Label{Text="网站加密方式",Font=UiTheme.F(9f),ForeColor=UiTheme.Sub,BackColor=Color.Transparent,TextAlign=ContentAlignment.MiddleRight};
            _cardAddr.Controls.Add(_protocolLabel);
            _http277=ProtocolButton277(false);
            _https277=ProtocolButton277(true);
            _cardAddr.Controls.AddRange(new Control[]{_http277,_https277});
            PaintProtocol277(true);
            var secureItem=contextMenuStrip.Items.Add("HTTPS · 加密共享",null,delegate{Protocol276(true);}) as ToolStripMenuItem;
            var plainItem=contextMenuStrip.Items.Add("HTTP · 明文共享",null,delegate{Protocol276(false);}) as ToolStripMenuItem;
            contextMenuStrip.Opening+=delegate{secureItem.Checked=_server.Tls;plainItem.Checked=!_server.Tls;};
            var certMenu=new ContextMenuStrip();
            _https277.ContextMenuStrip=_protocolLabel.ContextMenuStrip=certMenu;
            certMenu.Items.Add("查看网站证书 SHA-256 指纹",null,delegate{
                var leaf=_server.Cert;if(leaf!=null)MessageBox.Show(this,Lan.Fingerprint(leaf),"网站证书 SHA-256");
            });
            certMenu.Items.Add("新设备接入 · 导出证书与说明", null, delegate{Tls.Setup273(this,_server);});
            certMenu.Items.Add("查看 HTTPS 证书与微信访问状态", null, delegate
			{
				HttpServer httpServer = domainServer ?? _server;
				X509Certificate2 cert = httpServer.Cert;
				if (cert == null)
				{
					Toast("HTTPS 正在初始化");
				}
				else
				{
					string text = ((httpServer == _server) ? "本地签发的 IP 证书。Windows 主机上的信任设置不会同步到手机。微信可能提示证书无效并转到外部浏览器。要免导入访问，需配置手机信任的域名证书及内网 DNS。" : "已启用域名入口。请使用下方域名链接，手机需连接同一内网、能解析到主机并信任完整证书链。");
					MessageBox.Show(text + "\n\n" + _addrBox.Box.Text + "\n证书到期时间  " + cert.NotAfter.ToString("yyyy-MM-dd HH:mm") + "\n签发者  " + cert.Issuer, "HTTPS 与微信访问", MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
				}
			});
			certMenu.Items.Add("微信与浏览器 · HTTPS 域名设置", null, delegate
			{
				ConfigureDomain();
			});
			certMenu.Items.Add("信任本机 HTTPS 证书", null, delegate
			{
				Tls.Local(false);
			});
			certMenu.Items.Add("查看根证书指纹并导出给访客", null, delegate
			{
				Tls.Export();
			});
			certMenu.Items.Add("导入其他共享主机证书", null, delegate
			{
				Tls.Import();
			});
			contextMenuStrip.Items.Add("复制共享链接", null, delegate
			{
				Clipboard.SetText(_addrBox.Box.Text);
			});
			_addrBox.Box.ContextMenuStrip = contextMenuStrip;
			_cardAddr.ContextMenuStrip = contextMenuStrip;
			_detectBtn = new RoundedButton();
			_detectBtn.Text = "自动检测 IP";
			_detectBtn.Font = UiTheme.FB(9f);
			_detectBtn.Fill = UiTheme.Ghost;
			_detectBtn.FillHover = UiTheme.GhostHover;
			_detectBtn.Click += async delegate
			{
				_detectBtn.Enabled = false;
				_detectBtn.Text = "检测中…";
				try
				{
					string ip = await Task.Run(() => Util.LocalIP(true));
					if (!base.IsDisposed && !base.Disposing)
					{
						if (_server != null && _server.Tls)
						{
							try
							{
								_server.Cert = await Task.Run(() => Tls.GetCert());
							}
							catch
							{
								Toast("证书更新失败，请重启应用");
								return;
							}
						}
						ShowAddress(ip);
						if (_disco != null)
						{
							_disco.UpdateAddress(ip);
						}
						Toast((ip == "127.0.0.1") ? "未检测到局域网 IPv4，当前仅本机可用" : ("已检测本机 IP  " + ip));
					}
				}
				finally
				{
					if (!base.IsDisposed && !base.Disposing)
					{
						_detectBtn.Enabled = true;
						_detectBtn.Text = "自动检测 IP";
					}
				}
			};
			_cardAddr.Controls.Add(_detectBtn);
			_copyBtn = new RoundedButton();
			_copyBtn.Text = "复制链接";
			_copyBtn.Font = UiTheme.FB(9f);
			_copyBtn.Fill = UiTheme.Ghost;
			_copyBtn.FillHover = UiTheme.GhostHover;
			_copyBtn.Size = new Size(104, 40);
			_copyBtn.Click += delegate
			{
				try
				{
					Clipboard.SetText(_addrBox.Box.Text);
					Toast("已复制链接");
				}
				catch
				{
				}
			};
			_cardAddr.Controls.Add(_copyBtn);
			_openLinkBtn = new RoundedButton();
			_openLinkBtn.Text = "打开链接";
			_openLinkBtn.Font = UiTheme.FB(9f);
			_openLinkBtn.Fill = UiTheme.Accent;
			_openLinkBtn.FillHover = UiTheme.AccentHover;
			_openLinkBtn.Size = new Size(104, 40);
			_openLinkBtn.Click += delegate
			{
				if (_server.Tls&&domainServer == null)
				{
					Tls.Local(true);
				}
				string text = ((_server.Tls&&domainServer != null) ? _addrBox.Box.Text : ((_server.Tls?"https://":"http://")+"127.0.0.1:" + _server.Port + "/files/"));
				if (text.Length == 0)
				{
					return;
				}
				try
				{
					Process.Start(new ProcessStartInfo(text)
					{
						UseShellExecute = true
					});
					Toast("已在浏览器打开");
				}
				catch
				{
					Toast("打开失败，请手动复制到浏览器");
				}
			};
			_cardAddr.Controls.Add(_openLinkBtn);
			_cardPerm = new Card("访问权限");
			base.Controls.Add(_cardPerm);
			_swWrite = new ToggleSwitch();
			_swWrite.Checked = _cfg.AllowWrite;
			_swWrite.Toggled += delegate
			{
				_cfg.AllowWrite = _swWrite.Checked;
				_cfg.Save();
				Toast(_cfg.AllowWrite ? "已允许对方上传/删除文件" : "已设为只读，对方只能下载");
			};
			_cardPerm.Controls.Add(_swWrite);
			_lblWrite = new Label();
			_lblWrite.Text = "允许写入和删除";
			_lblWrite.Font = UiTheme.F(9f);
			_lblWrite.ForeColor = UiTheme.Text;
			_lblWrite.BackColor = UiTheme.Card;
			_lblWrite.TextAlign = ContentAlignment.MiddleLeft;
			_cardPerm.Controls.Add(_lblWrite);
			AddVisitorButton();
			_pwBox = new RoundedInput(false);
			_pwBox.Box.UseSystemPasswordChar = true;
			_pwBox.Placeholder = "设置访问密码，留空免密";
			_pwBox.Box.Text = _cfg.Password;
			_cardPerm.Controls.Add(_pwBox);
			_pwBtn = new RoundedButton();
			_pwBtn.Text = "保存密码";
			_pwBtn.Font = UiTheme.FB(9f);
			_pwBtn.Fill = UiTheme.Ghost;
			_pwBtn.FillHover = UiTheme.GhostHover;
			_pwBtn.Size = new Size(96, 36);
			_pwBtn.Click += delegate
			{
				_cfg.Password = (_pwBox.Box.Text ?? "").Trim();
				_cfg.Save();
				FileActions.ClearGlobalSessions();
				Toast((_cfg.Password == "") ? "已设为免密码访问" : "已设置访问密码");
			};
			_cardPerm.Controls.Add(_pwBtn);
			_cardDev = new Card("局域网设备");
			base.Controls.Add(_cardDev);
			_listFrame = new Inset();
			_cardDev.Controls.Add(_listFrame);
			_list = new ListBox();
			_list.BorderStyle = BorderStyle.None;
			_list.BackColor = UiTheme.RowBg;
			_list.ForeColor = UiTheme.Text;
			_list.ItemHeight = 48;
			_list.IntegralHeight = false;
			_list.Font = UiTheme.F(9f);
			_list.DrawMode = DrawMode.OwnerDrawFixed;
			_list.DrawItem += DrawPeer;
			_list.SelectedIndexChanged += delegate
			{
				_peerWeb.Enabled = _mountBtn.Enabled = _list.SelectedIndex >= 0;
			};
			_listFrame.Controls.Add(_list);
            _empty277=new Label{Text="未发现共享设备，可刷新或在下方输入地址",TextAlign=ContentAlignment.MiddleCenter,BackColor=UiTheme.RowBg,ForeColor=UiTheme.Sub,Font=UiTheme.F(9f),Dock=DockStyle.Fill};
            _listFrame.Controls.Add(_empty277);_empty277.BringToFront();
			_refreshBtn = new RoundedButton();
			_refreshBtn.Text = "刷新设备";
			_refreshBtn.Font = UiTheme.FB(8.6f);
			_refreshBtn.Fill = UiTheme.Ghost;
			_refreshBtn.FillHover = UiTheme.GhostHover;
			_refreshBtn.Size = new Size(84, 26);
			_refreshBtn.Click += delegate
			{
				RefreshDevices();
			};
			_cardDev.Controls.Add(_refreshBtn);
            _peerWeb=new RoundedButton{Text="打开网页",Font=_refreshBtn.Font,Fill=UiTheme.Ghost,FillHover=UiTheme.GhostHover,Enabled=false};
            _peerWeb.Click+=delegate{
                int i=_list.SelectedIndex;
                if(i<0||i>=_peers.Count){Toast("请先选择设备");return;}
                var p=_peers[i];
                if(!Lan.OnLink(p.Ip)||p.Port<1||p.Port>65535){Toast("设备地址无效");return;}
                if(p.LegacyMac){Task.Run(delegate{
                    bool http=Lan.IsPlainPeer276(p.Ip,p.Port);
                    InvokeIfRequired(delegate{try{Process.Start(new ProcessStartInfo(PeerUrl(new PeerItem{Ip=p.Ip,Port=p.Port,Plain276=http})){UseShellExecute=true});}catch{Toast("无法启动浏览器");}});
                });return;}
                try{Process.Start(new ProcessStartInfo(PeerUrl(p)){UseShellExecute=true});}
                catch{Toast("无法启动浏览器，请检查默认浏览器");}
            };
            _cardDev.Controls.Add(_peerWeb);
			_mipBox = new RoundedInput(false);
			_mipBox.Box.Font = UiTheme.F(9.5f);
			_mipBox.Placeholder = "输入 IP:端口或粘贴共享链接";
			_cardDev.Controls.Add(_mipBox);
			_connectBtn = new RoundedButton();
			_connectBtn.Text = "连接并挂载";
			_connectBtn.Font = UiTheme.FB(9f);
			_connectBtn.Size = new Size(104, 38);
			_connectBtn.Click += delegate
			{
				ManualConnect();
			};
			_cardDev.Controls.Add(_connectBtn);
			_removeBtn = new RoundedButton();
			_removeBtn.Text = "移除记录";
			_removeBtn.Font = UiTheme.FB(9f);
			_removeBtn.Fill = UiTheme.DangerBg;
			_removeBtn.FillHover = UiTheme.DangerHover;
			_removeBtn.TextColor = UiTheme.Danger;
			_removeBtn.Size = new Size(90, 38);
			_removeBtn.Click += delegate
			{
				RemoveManual();
			};
			_cardDev.Controls.Add(_removeBtn);
			_cardOps = new Card("");
			base.Controls.Add(_cardOps);
			_mountBtn = new RoundedButton();
			_mountBtn.Text = "挂载为磁盘";
			_mountBtn.Font = UiTheme.FB(9f);
			_mountBtn.Size = new Size(112, 38);
			_mountBtn.Enabled = false;
			_mountBtn.Click += delegate
			{
				MountSelected();
			};
			_cardOps.Controls.Add(_mountBtn);
			_unmountBtn = new RoundedButton();
			_unmountBtn.Text = "取消挂载";
			_unmountBtn.Font = UiTheme.FB(9f);
			_unmountBtn.Fill = UiTheme.Ghost;
			_unmountBtn.FillHover = UiTheme.GhostHover;
			_unmountBtn.Size = new Size(92, 38);
			_unmountBtn.Click += delegate
			{
				UnmountZ();
			};
			_cardOps.Controls.Add(_unmountBtn);
			_openBtn = new RoundedButton();
			_openBtn.Text = "打开共享盘";
			_openBtn.Font = UiTheme.FB(9f);
			_openBtn.Fill = UiTheme.Ghost;
			_openBtn.FillHover = UiTheme.GhostHover;
			_openBtn.Size = new Size(104, 38);
			_openBtn.Click += delegate
			{
				OpenShare();
			};
			_cardOps.Controls.Add(_openBtn);
			_swAuto = new ToggleSwitch();
			_swAuto.Toggled += delegate
			{
				SetAutostart(_swAuto.Checked);
			};
			_cardOps.Controls.Add(_swAuto);
			_lblAuto = new Label();
			_lblAuto.Text = "开机自启·后台重连";
			_lblAuto.Font = UiTheme.F(8.6f);
			_lblAuto.ForeColor = UiTheme.Text;
			_lblAuto.BackColor = Color.Transparent;
			_lblAuto.TextAlign = ContentAlignment.MiddleLeft;
			_cardOps.Controls.Add(_lblAuto);
			_swTop = new ToggleSwitch();
			_swTop.Toggled += delegate
			{
				SetTopmost(_swTop.Checked);
			};
			_cardOps.Controls.Add(_swTop);
			_lblTop = new Label();
			_lblTop.Text = "窗口置顶";
			_lblTop.Font = UiTheme.F(8.6f);
			_lblTop.ForeColor = UiTheme.Text;
			_lblTop.BackColor = Color.Transparent;
			_lblTop.TextAlign = ContentAlignment.MiddleLeft;
			_cardOps.Controls.Add(_lblTop);
			_toastLbl = new Label();
			_toastLbl.Text = "";
			_toastLbl.Font = UiTheme.F(9f);
			_toastLbl.ForeColor = UiTheme.Text;
			_toastLbl.BackColor = Color.FromArgb(255, 44, 56, 88);
			_toastLbl.AutoSize = true;
			_toastLbl.Padding = new Padding(16, 9, 16, 9);
			_toastLbl.Visible = false;
			base.Controls.Add(_toastLbl);
			_wheelFilter = new WheelRedirect();
			_wheelFilter.Targets.Add(_folderList);
			_wheelFilter.Targets.Add(_list);
			Application.AddMessageFilter(_wheelFilter);
			System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
			timer.Interval = 600;
			timer.Tick += delegate
			{
				HideBars(_folderList);
				HideBars(_list);
			};
			timer.Start();
			LayoutAll();
		}

		private void LayoutAll()
		{
			int num = base.ClientSize.Width;
			int num2 = base.ClientSize.Height;
			if (num < 120 || num2 < 120)
			{
				return;
			}
			int num3 = num < 720 ? 12 : 18;
			int cw = num - num3 * 2;
			int num4 = ((num2 < 700) ? 6 : ((num2 < 780) ? 10 : 12));
			int num5 = 38;
			_btnClose.SetBounds(num - 14 - 30, 6, 30, 26);
			_btnMax.SetBounds(num - 14 - 30 - 2 - 30, 6, 30, 26);
			_btnMin.SetBounds(num - 14 - 30 - 2 - 30 - 2 - 30, 6, 30, 26);
			_cardHead.SetBounds(num3, num5, cw, 60);
			LayoutHead(cw);
			num5 += 60 + num4;
			int num6 = RowHeight();
			int num7 = OpsMode(cw);
			int num8 = ((num7 == 2) ? 106 : 66);
			int num9 = 14;
			int free = num2-num5-num9-num8-4*num4-2*num6-6;
            int minShare = _cardShare.ContentTop+_folderList.ItemHeight+22;
            int minDevices = _cardDev.ContentTop+_list.ItemHeight+56;
            if(free<minShare+minDevices && WindowState==FormWindowState.Normal){
                MinimumSize=new Size(620,Height+minShare+minDevices-free);
                return;
            }
            int num21=Math.Max(minShare,Math.Min(free-minDevices,(int)(free*0.44)));
            int num22=free-num21;
            _cardShare.SetBounds(num3, num5, cw, num21);
			LayoutShare(cw, num21);
			num5 += num21 + num4;
			_cardAddr.SetBounds(num3, num5, cw, num6+6);num5+=6;
			LayoutRow(_cardAddr, _addrBox, _copyBtn, _openLinkBtn);
			num5 += num6 + num4;
			_cardPerm.SetBounds(num3, num5, cw, num6);
			LayoutPerm(cw, num6);
			num5 += num6 + num4;
			_cardOps.SetBounds(num3, num2 - num9 - num8, cw, num8);
			LayoutOps(cw, num8, num7);
			int num24 = num5;
			_cardDev.SetBounds(num3, num24, cw, num22);
			LayoutDev(cw, num22);
			if (_toastLbl != null && _toastLbl.Visible)
			{
				PlaceToast();
			}
		}

		private int ListHeight()
		{
			if (base.ClientSize.Height < 720)
			{
				return 78;
			}
			return 100;
		}

		private int ShareHeight(int rows)
		{
			int num = ((_cardShare == null) ? 34 : _cardShare.ContentTop);
			if (num < 26)
			{
				num = 26;
			}
			return num + ListHeight() + 8 + 30 + 10;
		}

		private void LayoutHead(int cw)
		{
			int num = 108;
			int num2 = 30;
			_toggleBtn.SetBounds(cw - 18 - num, (60 - num2) / 2, num, num2);
			int num3 = TextRenderer.MeasureText(_statusLbl.Text, _statusLbl.Font).Width + 2;
			int num4 = _toggleBtn.Left - 16 - num3;
			_statusLbl.SetBounds(num4, 19, num3, 22);
			_statusDot.SetBounds(num4 - 17, 26, 9, 9);
		}

		private RoundedButton ProtocolButton277(bool secure){
            var b=new RoundedButton{Text=secure?"HTTPS":"HTTP",Font=UiTheme.FB(9f),Radius=UiTheme.RCtl,AccessibleName=secure?"HTTPS 加密共享，右键管理证书":"HTTP 明文共享"};
            b.Click+=delegate{Protocol276(secure);};
            b.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter||e.KeyCode==Keys.Space){e.SuppressKeyPress=true;Protocol276(secure);}};
            return b;
        }
        private void PaintProtocol277(bool secure){
            foreach(var b in new[]{_http277,_https277}){
                bool active=(b==_https277)==secure;
                b.Fill=active?UiTheme.Accent:UiTheme.Ghost;
                b.FillHover=active?b.Fill:UiTheme.GhostHover;
                b.TextColor=active?Color.White:UiTheme.Text;
                b.AccessibleDescription=active?"当前使用":"点击切换";
                b.Invalidate();
            }
        }
        private void Protocol276(bool secure,bool confirmed=false){
            if(_server==null||!_server.Running||_server.Tls==secure)return;
            if(Disk272.Count>0){Toast("请先取消挂载再切换协议");return;}
            if(!secure&&!confirmed&&MessageBox.Show(this,"HTTP 会明文传输文件、消息和密码，仅适用于可信局域网。切换将中断现有连接，重启后恢复 HTTPS。继续吗？","切换至 HTTP",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
            if(secure&&_server.Cert==null){Toast("HTTPS 证书尚未就绪");return;}
            _server.PlainLan276=!secure;_server.Tls=secure;
            _cfg.Visitors.Stop();
            if(_disco!=null){_disco.Plain276=!secure;_disco.PokeNow();}
            ShowAddress(Util.LocalIP());Toast("已切换协议，请重新复制链接");
        }
        private void ShowAddress(string ip)
		{
			int num = ((_server != null) ? _server.Port : 8422);
			bool plain=_server!=null&&!_server.Tls;
            HttpServer httpServer = plain?null:domainServer;
            PaintProtocol277(!plain);
            _cardAddr.SetTitle(plain?"共享链接   ·   明文":httpServer==null?"共享链接":"共享链接   ·   加密域名");
            _cardAddr.Title.ForeColor=plain?Color.FromArgb(255,189,109):UiTheme.Text;
            _addrBox.Box.Text = (plain?"http://":"https://") + ((httpServer == null) ? (ip + ":" + num) : httpServer.Authority) + "/files/";
		}

		private void LayoutRow(Card card, RoundedInput box, RoundedButton btn, RoundedButton btn2)
		{
			int num = card.Width;
			int contentTop = card.ContentTop+6;
            int w=num<670?82:96;
            btn2.SetBounds(num-18-w,contentTop,w,30);
            btn.SetBounds(btn2.Left-8-w,contentTop,w,30);
            int top=contentTop-38;
            _http277.SetBounds(btn.Left,top,btn.Width,btn.Height);
            _https277.SetBounds(btn2.Left,top,btn2.Width,btn2.Height);
            _protocolLabel.SetBounds(btn.Left-142,top,130,30);
            int detect=num<670?96:106;
            _detectBtn.SetBounds(btn.Left-8-detect,contentTop,detect,30);
            box.SetBounds(18,contentTop,_detectBtn.Left-26,30);
        }

        private int RowHeight()
		{
			int num = ((_cardAddr == null) ? 34 : _cardAddr.ContentTop);
			if (num < 26)
			{
				num = 26;
			}
			return num + 30 + 10;
		}

		private void LayoutShare(int cw, int h)
		{
			int top=_cardShare.ContentTop;
            int y=(top-26)/2;
            _delFolderBtn.SetBounds(cw-110,y,92,26);
            _openFolderBtn.SetBounds(cw-214,y,96,26);
            _addFolderBtn.SetBounds(cw-314,y,92,26);
            _folderFrame.SetBounds(18,top,cw-36,h-top-10);
            _folderList.SetBounds(5,5,_folderFrame.Width-10,_folderFrame.Height-10);
            RoundRegion(_folderList,8);
            RoundRegion(_folderFrame,10);
            HideBars(_folderList);
        }

        private void LayoutPerm(int cw, int h)
		{
			int contentTop = _cardPerm.ContentTop;
			if (_visitorButton != null)
			{
				int num = Math.Min(Math.Max(168, TextRenderer.MeasureText(_visitorButton.Text, _visitorButton.Font).Width + 24), cw - 48);
				_cardPerm.Title.Text = "访问权限";
				_visitorButton.SetBounds(cw - num - 18, Math.Max(3, (contentTop - 26) / 2), num, 26);
			}
			_swWrite.SetBounds(18, contentTop + 3, 44, 24);
			_lblWrite.SetBounds(70, contentTop + 2, 118, 26);
			int num2 = 96;
			_pwBtn.SetBounds(cw - 18 - num2, contentTop, num2, 30);
			int num3 = 190;
            int num4 = _pwBtn.Left - 8 - num3;
			if (num4 < 90)
			{
				num4 = 90;
			}
			_pwBox.Placeholder = ((num4 < 170) ? "留空 = 免密码" : "设置访问密码，留空免密");
			_pwBox.SetBounds(num3, contentTop, num4, 30);
		}

		private void DrawFolder(object s, DrawItemEventArgs e)
		{
			if (e.Index < 0 || e.Index >= _folderList.Items.Count)
			{
				return;
			}
			Graphics graphics = e.Graphics;
			Rx.HiQ(graphics);
			bool flag = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
			Rectangle r = new Rectangle(e.Bounds.X + 1, e.Bounds.Y + 1, e.Bounds.Width - 3, e.Bounds.Height - 3);
			using (GraphicsPath path = Rx.Round(r, 8))
			{
				using (SolidBrush brush = new SolidBrush(flag ? UiTheme.Ghost : UiTheme.RowBg))
				{
					graphics.FillPath(brush, path);
				}
			}
			string text = _folderList.Items[e.Index].ToString();
			TextRenderer.DrawText(graphics, text, UiTheme.F(9f), new Rectangle(r.X + 10, r.Y, r.Width - 14, r.Height), UiTheme.Text, TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter);
		}

		private void AddFolder()
		{
			using (FolderBrowserDialog folderBrowserDialog = new FolderBrowserDialog())
			{
				folderBrowserDialog.Description = "选择要共享的文件夹（可重复添加多个）";
				folderBrowserDialog.ShowNewFolderButton = true;
				if (folderBrowserDialog.ShowDialog(this) != DialogResult.OK)
				{
					return;
				}
				List<string> list = _cfg.Folders();
				if (!Lan.LocalPath(folderBrowserDialog.SelectedPath))
				{
					Toast("仅支持本地磁盘上的文件夹");
					return;
				}
				string text = folderBrowserDialog.SelectedPath.TrimEnd('\\');
				if (text.Length == 2)
				{
					text += "\\";
				}
				for (int i = 0; i < list.Count; i++)
				{
					if (string.Equals(list[i].TrimEnd('\\'), text, StringComparison.OrdinalIgnoreCase))
					{
						Toast("这个目录已经在共享列表里了");
						return;
					}
				}
				list.Add(text);
				_cfg.SetFolders(list);
				_cfg.Save();
				RefreshState();
				Toast("已添加共享目录：" + Path.GetFileName(text));
			}
		}

		private void RemoveFolder()
		{
			int selectedIndex = _folderList.SelectedIndex;
			if (selectedIndex < 0)
			{
				Toast("先在列表里选中要移除的目录");
				return;
			}
			List<string> list = _cfg.Folders();
			if (selectedIndex < list.Count)
			{
				list.RemoveAt(selectedIndex);
				_cfg.SetFolders(list);
				_cfg.Save();
				RefreshState();
				Toast("已移除该共享目录");
			}
		}

		private void OpenFolder()
		{
			List<string> list = _cfg.Folders();
			if (list.Count == 0)
			{
				Toast("先添加一个共享文件夹");
				return;
			}
			int num = _folderList.SelectedIndex;
			if (num < 0 || num >= list.Count)
			{
				num = 0;
			}
			string text = list[num];
			try
			{
				Process.Start("explorer.exe", "\"" + text + "\"");
			}
			catch
			{
				Toast("打开失败：" + text);
			}
		}

		private void RefreshDevices()
		{
			if (_disco != null)
			{
				_disco.PokeNow();
			}
			RefreshPeers();
			Toast("正在重新搜索局域网设备");
		}

		private int ToggleGroupW()
		{
			Size size = TextRenderer.MeasureText(_lblAuto.Text, _lblAuto.Font);
			Size size2 = TextRenderer.MeasureText(_lblTop.Text, _lblTop.Font);
			return 52 + size.Width + 20 + 44 + 8 + size2.Width;
		}

		private int OpsMode(int cw)
		{
			int num = 370 + ToggleGroupW() + 22;
			if (cw >= num)
			{
				return 0;
			}
			int num2 = 320 + ToggleGroupW() + 22;
			if (cw >= num2)
			{
				return 1;
			}
			return 2;
		}

		private bool NeedWrapOps(int cw)
		{
			return OpsMode(cw) == 2;
		}

		private void LayoutOps(int cw, int h, int mode)
		{
			bool flag = mode == 2;
			int num = (flag ? 12 : ((h - 30) / 2));
			int num2 = ((mode == 1) ? 96 : 112);
			int num3 = ((mode == 1) ? 82 : 92);
			int num4 = ((mode == 1) ? 92 : 104);
			int num5 = ((mode == 1) ? 6 : 8);
			int num6 = 18;
			_mountBtn.SetBounds(num6, num, num2, 30);
			num6 += num2 + num5;
			_unmountBtn.SetBounds(num6, num, num3, 30);
			num6 += num3 + num5;
			_openBtn.SetBounds(num6, num, num4, 30);
			int num7 = (flag ? (h - 36 - 14) : ((h - 24) / 2));
			int num8 = cw - 18 - ToggleGroupW();
			if (num8 < 22)
			{
				num8 = 22;
			}
			Size size = TextRenderer.MeasureText(_lblAuto.Text, _lblAuto.Font);
			Size size2 = TextRenderer.MeasureText(_lblTop.Text, _lblTop.Font);
			_swAuto.SetBounds(num8, num7, 44, 24);
			_lblAuto.SetBounds(num8 + 52, num7 - 1, size.Width + 4, 26);
			int num9 = num8 + 52 + size.Width + 20;
			_swTop.SetBounds(num9, num7, 44, 24);
			_lblTop.SetBounds(num9 + 52, num7 - 1, size2.Width + 4, 26);
		}

		internal static string PeerUrl(PeerItem p){return (p.Plain276?"http://":"https://")+IPAddress.Parse(p.Ip)+":"+p.Port+"/files/";}
        private void LayoutDev(int cw, int h)
		{
			int top=_cardDev.ContentTop;
            _refreshBtn.SetBounds(cw-110,(top-26)/2,92,26);
            _peerWeb.SetBounds(cw-210,_refreshBtn.Top,92,26);
            int y=h-40;
            _listFrame.SetBounds(18,top,cw-36,y-top-8);
            _list.SetBounds(3,3,_listFrame.Width-6,_listFrame.Height-6);
            RoundRegion(_list,8);
            RoundRegion(_listFrame,10);
            HideBars(_list);
            _removeBtn.SetBounds(cw-114,y,96,30);
            _connectBtn.SetBounds(_removeBtn.Left-112,y,104,30);
            _mipBox.SetBounds(18,y,_connectBtn.Left-26,30);
        }

        [DllImport("user32.dll")]
		private static extern bool ShowScrollBar(IntPtr hWnd, int wBar, bool bShow);

		[DllImport("user32.dll")]
		private static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int X, int Y, int cx, int cy, uint uFlags);

		private void EnforceTopmost()
		{
			try
			{
				if (base.TopMost != _cfg.Topmost)
				{
					base.TopMost = _cfg.Topmost;
					SetWindowPos(base.Handle, _cfg.Topmost ? new IntPtr(-1) : new IntPtr(-2), 0, 0, 0, 0, 3u);
				}
			}
			catch
			{
			}
		}

		[DllImport("user32.dll")]
		private static extern IntPtr WindowFromPoint(Point p);

		[DllImport("user32.dll")]
		private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

		[DllImport("user32.dll")]
		private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int newValue);

		private void HideBars(Control c)
		{
			try
			{
				if (c != null && c.IsHandleCreated)
				{
					ShowScrollBar(c.Handle, 1, false);
					ShowScrollBar(c.Handle, 0, false);
					int windowLong = GetWindowLong(c.Handle, -16);
					if ((windowLong & 0x200000) != 0)
					{
						SetWindowLong(c.Handle, -16, windowLong & -2097153);
						c.Invalidate();
					}
				}
			}
			catch
			{
			}
		}

		private void RoundRegion(Control c, int radius)
		{
			if (c == null || c.Width < 4 || c.Height < 4)
			{
				return;
			}
			try
			{
				Region region = c.Region;
				c.Region = new Region(Rx.Round(new Rectangle(0, 0, c.Width, c.Height), radius));
				if (region != null)
				{
					region.Dispose();
				}
			}
			catch
			{
			}
		}

		protected override void OnResize(EventArgs e)
		{
			base.OnResize(e);
			if (base.WindowState == FormWindowState.Minimized)
			{
				SetIdle(true);
				return;
			}
			if (_cardHead != null)
			{
				LayoutAll();
				ApplyRound();
			}
			if (base.WindowState == FormWindowState.Minimized)
			{
				SetIdle(true);
			}
			else if (base.Visible)
			{
				SetIdle(false);
			}
		}

		private void SetIdle(bool on)
		{
			if (_idleMode == on)
			{
				return;
			}
			_idleMode = on;
			try
			{
				if (_disco != null)
				{
					_disco.Idle = on;
				}
			}
			catch
			{
			}
			try
			{
				if (_timer != null)
				{
					if (on)
					{
						_timer.Stop();
					}
					else
					{
						_timer.Interval = 2000;
						_timer.Start();
						RefreshPeers();
					}
				}
			}
			catch
			{
			}
			Util.SetLowPriority(on);
			if (on)
			{
				if (_bgCache != null)
				{
					_bgCache.Dispose();
					_bgCache = null;
				}
				Util.TrimMemory();
			}
			try
			{
				if (on)
				{
					if (_idleTrim == null)
					{
						_idleTrim = new System.Windows.Forms.Timer();
						_idleTrim.Interval = 60000;
						_idleTrim.Tick += delegate
						{
							if (_idleMode)
							{
								Util.TrimMemory();
							}
						};
					}
					_idleTrim.Start();
				}
				else if (_idleTrim != null)
				{
					_idleTrim.Stop();
				}
			}
			catch
			{
			}
		}

		protected override void OnVisibleChanged(EventArgs e)
		{
			base.OnVisibleChanged(e);
			if (base.Visible && base.WindowState != FormWindowState.Minimized)
			{
				SetIdle(false);
			}
		}

		private void DrawPeer(object s, DrawItemEventArgs e)
		{
			if (e.Index < 0 || e.Index >= _peers.Count)
			{
				return;
			}
			PeerItem peerItem = _peers[e.Index];
			Graphics graphics = e.Graphics;
			graphics.SmoothingMode = SmoothingMode.AntiAlias;
			bool flag = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
			Rectangle r = new Rectangle(3, e.Bounds.Y + 2, Math.Max(1, e.Bounds.Width - 8), e.Bounds.Height - 4);
			using (GraphicsPath path = Rx.Round(r, 10))
			{
				using (SolidBrush brush = new SolidBrush(flag ? UiTheme.SelRow : Color.FromArgb(255, 29, 37, 58)))
				{
					graphics.FillPath(brush, path);
				}
			}
			using (SolidBrush brush2 = new SolidBrush(peerItem.Online ? UiTheme.Green : UiTheme.GrayDot))
			{
				graphics.FillEllipse(brush2, r.X + 14, r.Y + (r.Height - 8) / 2, 8, 8);
			}
			string text = peerItem.Ip + ":" + peerItem.Port + (peerItem.Plain276?" · HTTP":"") + ((peerItem.Share != "") ? (" · " + peerItem.Share) : "") + (peerItem.Online ? "" : !peerItem.CheckedPort?" · 检测中":peerItem.Announced?" · 已发现，端口不通":" · 离线") + (peerItem.Manual ? " · 手动" : " · 自动发现");
			Font font = UiTheme.FB(9.6f);
			Font font2 = UiTheme.F(8.2f);
			TextRenderer.DrawText(graphics, peerItem.Name, font, new Rectangle(r.X + 32, r.Y + 6, r.Width - 120, 20), UiTheme.Text, TextFormatFlags.NoPrefix);
			TextRenderer.DrawText(graphics, text, font2, new Rectangle(r.X + 32, r.Y + 26, r.Width - 120, 16), UiTheme.Sub, TextFormatFlags.NoPrefix);
			if (peerItem.Online)
			{
				TextRenderer.DrawText(graphics, "在线", font2, new Rectangle(r.Right - 62, r.Y + (r.Height - 16) / 2, 50, 16), UiTheme.Green, TextFormatFlags.Right);
			}
			font.Dispose();
			font2.Dispose();
		}

		public List<PeerItem> CurrentPeers()
		{
			return _disco==null?_peers:_disco.Snapshot(_cfg);
		}

		internal string KnownPeerName(string ip)
		{
			string discovered = "";
			PeerItem peerItem = _peers.FirstOrDefault((PeerItem x) => x.Online && x.Ip == ip && x.Name != ip);
			if (peerItem != null) discovered = peerItem.Name;
			return VisitorGate.DisplayName29(_cfg, ip, "", discovered);
		}

		private static byte[] ChatNotifyWav29()
		{
			const int sampleRate = 44100;
			double duration = 0.52;
			int count = (int)(sampleRate * duration);
			using (MemoryStream ms = new MemoryStream(44 + count * 2))
			using (BinaryWriter w = new BinaryWriter(ms))
			{
				int dataBytes = count * 2;
				w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + dataBytes); w.Write(Encoding.ASCII.GetBytes("WAVE"));
				w.Write(Encoding.ASCII.GetBytes("fmt ")); w.Write(16); w.Write((short)1); w.Write((short)1);
				w.Write(sampleRate); w.Write(sampleRate * 2); w.Write((short)2); w.Write((short)16);
				w.Write(Encoding.ASCII.GetBytes("data")); w.Write(dataBytes);
				for (int i = 0; i < count; i++)
				{
					double t = (double)i / sampleRate;
					double sample = 0;
					double[][] notes = new[] { new[] { 659.25, 0.0, 0.42, 0.055 }, new[] { 987.77, 0.075, 0.42, 0.040 } };
					foreach (double[] n in notes)
					{
						double start = n[1], len = n[2], peak = n[3];
						if (t < start || t > start + len) continue;
						double local = t - start;
						double attack = Math.Min(1, local / 0.018);
						double decay = Math.Exp(-3.2 * Math.Max(0, local - 0.018) / len);
						sample += Math.Sin(2 * Math.PI * n[0] * local) * peak * attack * decay;
					}
					short value = (short)Math.Max(-32768, Math.Min(32767, sample * 32767));
					w.Write(value);
				}
				w.Flush();
				return ms.ToArray();
			}
		}

		private static void PlayChatSound29()
		{
			byte[] wav = ChatNotifyWav29();
			System.Threading.Tasks.Task.Run(delegate
			{
				try
				{
					using (MemoryStream ms = new MemoryStream(wav))
					using (System.Media.SoundPlayer player = new System.Media.SoundPlayer(ms))
						player.PlaySync();
				}
				catch { }
			});
		}

		public void InvokeIfRequired(Action a)
		{
			if (base.IsDisposed)
			{
				return;
			}
			if (base.InvokeRequired)
			{
				try
				{
					BeginInvoke(a);
					return;
				}
				catch
				{
					return;
				}
			}
			a();
		}

		private void PlaceToast()
		{
			int preferredWidth = _toastLbl.PreferredWidth;
			int preferredHeight = _toastLbl.PreferredHeight;
			_toastLbl.SetBounds(Math.Max(10, (base.Width - preferredWidth) / 2), 38, preferredWidth, preferredHeight);
			using (GraphicsPath path = Rx.Round(new Rectangle(0, 0, preferredWidth, preferredHeight), preferredHeight / 2))
			{
				Region region = _toastLbl.Region;
				_toastLbl.Region = new Region(path);
				if (region != null)
				{
					region.Dispose();
				}
			}
		}

		private void Toast(string msg)
		{
			_toastLbl.Text = msg;
			_toastLbl.Visible = true;
			PlaceToast();
			_toastLbl.BringToFront();
			System.Windows.Forms.Timer t = new System.Windows.Forms.Timer();
			t.Interval = 5000;
			t.Tick += delegate
			{
				_toastLbl.Visible = false;
				t.Stop();
				t.Dispose();
			};
			t.Start();
		}

		public int TlsPort()
		{
			if (_tls == null||!_tls.Tls)
			{
				return 0;
			}
			return _tls.Port;
		}

		internal void RefreshDrives272(){
            string drive=Disk272.First;
            _unmountBtn.Enabled=drive!=null;
            _openBtn.Text=drive==null?"打开共享盘":"已挂载 "+drive+(Disk272.Count>1?" 等":"");
        }
        public void RefreshState()
		{
            RefreshDrives272();
			_statusLbl.Text = (_cfg.Running ? "共享已开启" : "共享已关闭");
			_statusDot.C = (_cfg.Running ? UiTheme.Green : UiTheme.GrayDot);
			_statusDot.Invalidate();
			_toggleBtn.Text = (_cfg.Running ? "关闭共享" : "启动共享");
			ShowAddress(Util.LocalIP());
			if (_folderList != null)
			{
				_folderList.BeginUpdate();
				_folderList.Items.Clear();
				List<string> list = _cfg.Folders();
				for (int i = 0; i < list.Count; i++)
				{
					_folderList.Items.Add(list[i]);
				}
				if (_folderList.Items.Count == 0)
				{
					_folderList.Items.Add("（还没有共享目录，点下面「添加目录」）");
				}
				_folderList.EndUpdate();
				if (_shareRows != _folderList.Items.Count)
				{
					_shareRows = _folderList.Items.Count;
					if (_cardHead != null)
					{
						LayoutAll();
					}
				}
			}
			if (_swWrite != null)
			{
				_swWrite.Checked = _cfg.AllowWrite;
			}
			LayoutHead(_cardHead.Width);
		}

		public void RefreshPeers()
		{
			if (_disco == null)
			{
				return;
			}
			List<PeerItem> list = _disco.Snapshot(_cfg);
			StringBuilder stringBuilder = new StringBuilder();
			for (int i = 0; i < list.Count; i++)
			{
				stringBuilder.Append(list[i].Ip).Append('|').Append(list[i].Port)
					.Append('|')
					.Append(list[i].Online ? 1 : 0)
					.Append('|')
					.Append(list[i].Announced).Append(list[i].CheckedPort).Append(list[i].Plain276).Append(list[i].Share).Append(list[i].Name)
					.Append(';');
			}
			string text = stringBuilder.ToString();
			if (text == _peerSig && _list.Items.Count == list.Count)
			{
				_peers = list;
				return;
			}
			_peerSig = text;
			string text2 = ((_list.SelectedIndex >= 0 && _list.SelectedIndex < _peers.Count) ? (_peers[_list.SelectedIndex].Ip + ":" + _peers[_list.SelectedIndex].Port) : null);
			_peers = list;
			int num = -1;
			_list.BeginUpdate();
			_list.Items.Clear();
			for (int j = 0; j < _peers.Count; j++)
			{
				_list.Items.Add(_peers[j]);
				string text3 = _peers[j].Ip + ":" + _peers[j].Port;
				if (text3 == text2)
				{
					num = j;
				}
			}
			if (num >= 0)
			{
				_list.SelectedIndex = num;
			}
			_list.EndUpdate();
            _empty277.Visible=_list.Items.Count==0;
            _peerWeb.Enabled = _mountBtn.Enabled = _list.SelectedIndex >= 0;
		}

		private void ToggleShare()
		{
			if (!_cfg.Running && _cfg.Folders().Count == 0)
			{
				AddFolder();
				if (_cfg.Folders().Count == 0)
				{
					Toast("请先添加一个共享文件夹");
					return;
				}
			}
			_cfg.Running = !_cfg.Running;
			if (!_cfg.Running)
			{
				_cfg.Visitors.Stop();
                Task.Run(()=>Disk272.Release(false,true));
			}
			_cfg.Save();
			RefreshState();
			Toast(_cfg.Running ? "共享已开启，同一网络设备即可访问" : "共享已关闭");
		}

		private void PickFolder()
		{
			AddFolder();
		}

		private void ManualConnect()
		{
			string text = _mipBox.Box.Text.Trim();
			if (text == "")
			{
				if(_list.SelectedIndex>=0)MountSelected();else Toast("请选择设备或输入 IP:端口");
				return;
			}
			bool http=text.StartsWith("http://",StringComparison.OrdinalIgnoreCase);
            text=Regex.Replace(text,@"^https?://","",RegexOptions.IgnoreCase).Split('/')[0];
            string ip = text;
            int result = 8422;
			int num = text.LastIndexOf(':');
			if (num > 0)
			{
				ip = text.Substring(0, num);
				int.TryParse(text.Substring(num + 1), out result);
			}
			_mipBox.Box.Text = "";
			MountPeer(ip, result,http);
		}

		private void RemoveManual()
		{
			if (_list.SelectedIndex < 0)
			{
				Toast("请先选中一个设备");
				return;
			}
			PeerItem p = _peers[_list.SelectedIndex];
			string key = p.Ip + ":" + p.Port;
			string text = _cfg.Manual.FirstOrDefault((string x) => x == key || x == p.Ip || x.StartsWith(p.Ip + ":"));
			if (text != null||_cfg.LastIp==p.Ip)
            {
                if(_cfg.LastIp==p.Ip){
                    lock(MountManager.Drives)if(MountManager.Drives.Count!=0){Toast("请先取消挂载");return;}
                    _cfg.LastIp="";_cfg.LastShare="";
                }
                _cfg.Manual.Remove(text);
				_cfg.Save();
				Toast("已移除手动记录 " + p.Ip);
			}
			else
			{
				Toast("自动发现的设备无需移除");
			}
			RefreshPeers();
		}

		private void MountSelected()
		{
			if (_list.SelectedIndex < 0)
			{
				Toast("请先选中一个设备");
				return;
			}
			PeerItem peerItem = _peers[_list.SelectedIndex];
			if(peerItem.LegacyMac){
                Task.Run(delegate{bool http=Lan.IsPlainPeer276(peerItem.Ip,peerItem.Port);InvokeIfRequired(delegate{MountPeer(peerItem.Ip,peerItem.Port,http);});});
            }else MountPeer(peerItem.Ip,peerItem.Port,peerItem.Plain276);
        }

        private bool ConfirmHttp276(string ip,int port){
            return MessageBox.Show(this,"对方使用 HTTP，密码和文件将明文传输。请核对设备 "+ip+":"+port+"，仅在可信网络继续。","HTTP 挂载",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)==DialogResult.Yes;
        }
        internal void BeginMountStatus30(string target)
        {
            MountNonce30++;
            MountPhase30="busy";
            MountMessage30="正在连接 "+target+" …";
            MountDetail30="";
        }

        internal void FinishMountStatus30(string phase,string message,string detail)
        {
            MountPhase30=String.IsNullOrEmpty(phase)?"error":phase;
            MountMessage30=message??"";
            MountDetail30=detail??"";
        }

        private void MountPeer(string ip, int port,bool plain=false,string selected=null)
        {
            string target=ip+":"+port;
            BeginMountStatus30(target);
            if(!Lan.OnLink(ip)||port<1||port>65535){FinishMountStatus30("error","请检查局域网 IPv4 和端口","");Toast("请检查局域网 IPv4 和端口");return;}
            if(plain&&selected==null&&!ConfirmHttp276(ip,port)){FinishMountStatus30("cancel","已取消 HTTP 明文连接","");return;}
			string key = ip + ":" + port;
			string saved = (!plain&&_cfg.PeerPw.ContainsKey(key) ? _cfg.PeerPw[key] : null);
			string auth = ((saved != null) ? MountManager.BasicAuth("guest", saved) : null);
			Toast("正在连接并挂载 " + ip + ":" + port + " …");
			Task.Factory.StartNew(delegate
			{
				MountManager.Result r = MountManager.Mount(ip, port, _cfg, auth,plain,selected);
                if(!plain && r.PeerFingerprint!=null){
                    bool confirmed=false;
                    InvokeSync(delegate{
                        confirmed=MessageBox.Show(this,"Windows 无法验证 "+key+" 的证书颁发者。请在对方设备上查看网站证书（不是根证书），核对 SHA-256 指纹：\n\n"+r.PeerFingerprint+"\n\n仅在指纹完全一致时选择“是”。仅本次运行信任该地址的这张证书，不修改系统设置。","核对共享主机证书",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)==DialogResult.Yes;
                    });
                    if(!confirmed){FinishMountStatus30("cancel","已取消证书确认","");return;}
                    if(!Lan.ConfirmPeer(ip,port,r.PeerFingerprint)){FinishMountStatus30("cancel","证书已变化或校验失效，请重新挂载并核对指纹","");return;}
                    saved=null;auth=null;r=MountManager.Mount(ip,port,_cfg,null,false,selected);
                }
                if(!plain&&r.TryHttp276&&Lan.IsPlainPeer276(ip,port)){
                    InvokeSync(delegate{plain=ConfirmHttp276(ip,port);});
                    if(!plain){FinishMountStatus30("cancel","已取消 HTTP 明文连接","");return;}
                    saved=null;r=MountManager.Mount(ip,port,_cfg,null,true,selected);
                }
				if (!r.Ok && r.PeerHasPw)
				{
					for (int i = 0; i < 3; i++)
					{
						if (r.Ok)
						{
							break;
						}
						string acc = null;
						string pw = null;
						bool rem = false;
						bool okDlg = false;
						string prefill = ((i == 0) ? saved : null);
						InvokeSync(delegate
						{
							okDlg = AskPeerCredential(ip, port, prefill, out acc, out pw, out rem);
						});
						if (!okDlg)
						{
							r.Message = "已取消连接";
							r.Detail = "";
							FinishMountStatus30("cancel",r.Message,r.Detail);
							break;
						}
						if (!plain&&rem)
						{
							_cfg.PeerPw[key] = pw;
							_cfg.Save();
						}
						else if (!plain&&_cfg.PeerPw.ContainsKey(key))
						{
							_cfg.PeerPw.Remove(key);
							_cfg.Save();
						}
						r = MountManager.Mount(ip, port, _cfg, MountManager.BasicAuth(acc, pw),plain,selected);
					}
				}
				if(r.Ok)FinishMountStatus30("ok",r.Message,r.Detail);
				else if((r.Message??"").Contains("取消"))FinishMountStatus30("cancel",r.Message,r.Detail);
				else FinishMountStatus30("error",r.Message,r.Detail);
				InvokeIfRequired(delegate
				{
					Toast(r.Ok ? r.Message : (r.Message + " " + r.Detail)); if(selected!=null)MessageBox.Show(this,r.Message+" "+r.Detail,"网页挂载");
					RefreshState();
					RefreshPeers();
				});
			});
		}

		private void InvokeSync(Action a)
		{
			if (base.IsDisposed)
			{
				return;
			}
			if (base.InvokeRequired)
			{
				object lk = new object();
				bool done = false;
				BeginInvoke((MethodInvoker)delegate
				{
					try
					{
						a();
					}
					finally
					{
						lock (lk)
						{
							done = true;
							Monitor.Pulse(lk);
						}
					}
				});
				lock (lk)
				{
					while (!done)
					{
						Monitor.Wait(lk);
					}
					return;
				}
			}
			a();
		}

		private bool AskPeerCredential(string ip, int port, string savedPw, out string acc, out string pw, out bool remember)
		{
			acc = "guest";
			pw = "";
			remember = false;
			Form form = new Form();
			form.Text = "连接 " + ip + ":" + port;
			form.FormBorderStyle = FormBorderStyle.FixedDialog;
			form.MaximizeBox = false;
			form.MinimizeBox = false;
			form.ShowInTaskbar = false;
			form.StartPosition = FormStartPosition.CenterParent;
			form.Size = new Size(380, 235);
			form.BackColor = UiTheme.Card;
			Label label = new Label();
			label.Text = "对方开启了密码保护，请输入账号和密码";
			label.ForeColor = UiTheme.Sub;
			label.SetBounds(20, 15, 330, 20);
			Label label2 = new Label();
			label2.Text = "账号";
			label2.ForeColor = UiTheme.Text;
			label2.SetBounds(20, 48, 60, 24);
			TextBox textBox = new TextBox();
			textBox.Text = "guest";
			textBox.SetBounds(90, 45, 250, 26);
			Label label3 = new Label();
			label3.Text = "密码";
			label3.ForeColor = UiTheme.Text;
			label3.SetBounds(20, 86, 60, 24);
			TextBox textBox2 = new TextBox();
			textBox2.UseSystemPasswordChar = true;
			textBox2.SetBounds(90, 83, 250, 26);
			if (!string.IsNullOrEmpty(savedPw))
			{
				textBox2.Text = savedPw;
			}
			CheckBox checkBox = new CheckBox();
			checkBox.Text = "记住密码，下次自动连接";
			checkBox.ForeColor = UiTheme.Sub;
			checkBox.SetBounds(90, 118, 240, 24);
			checkBox.Checked = savedPw != null;
			Button button = new Button();
			button.Text = "连接";
			button.BackColor = UiTheme.Accent;
			button.ForeColor = Color.White;
			button.FlatStyle = FlatStyle.Flat;
			button.SetBounds(160, 155, 85, 30);
			Button button2 = new Button();
			button2.Text = "取消";
			button2.ForeColor = UiTheme.Text;
			button2.FlatStyle = FlatStyle.Flat;
			button2.SetBounds(255, 155, 85, 30);
			button.DialogResult = DialogResult.OK;
			button2.DialogResult = DialogResult.Cancel;
			form.Controls.Add(label);
			form.Controls.Add(label2);
			form.Controls.Add(textBox);
			form.Controls.Add(label3);
			form.Controls.Add(textBox2);
			form.Controls.Add(checkBox);
			form.Controls.Add(button);
			form.Controls.Add(button2);
			form.AcceptButton = button;
			form.CancelButton = button2;
			DialogResult dialogResult = form.ShowDialog(this);
			if (dialogResult != DialogResult.OK)
			{
				return false;
			}
			acc = textBox.Text.Trim();
			pw = textBox2.Text;
			remember = checkBox.Checked;
			return pw.Length > 0;
		}

		private void UnmountZ()
		{
			Task.Factory.StartNew(delegate
			{
				string msg = MountManager.UnmountAll();
				InvokeIfRequired(delegate
				{
					Toast(msg);
					RefreshState();
				});
			});
		}

		private void OpenShare()
		{
			try
			{
				string text = Disk272.First;
				if (text != null)
				{
					Process.Start(text + "\\");
				}
				else if (Directory.Exists(_cfg.FirstFolder()))
				{
					Process.Start(_cfg.FirstFolder());
				}
				else
				{
					Toast("没有可打开的目录");
				}
			}
			catch (Exception ex)
			{
				Toast("打开失败: " + ex.Message);
			}
		}

		private void SetAutostart(bool on)
		{
			Task.Factory.StartNew(delegate
			{
				string err;
				bool ok = Autostart.Set(on, out err);
				InvokeIfRequired(delegate
				{
					if (!ok)
					{
						_swAuto.Checked = !on;
						_swAuto.Invalidate();
						Toast("设置失败: " + err);
					}
					else
					{
						Toast(on ? "已设置开机后台启动并自动重连" : "已关闭开机自启");
					}
					_cfg.Autostart = on && ok;
					_cfg.Save();
				});
			});
		}

		private void SetTopmost(bool on)
		{
			_cfg.Topmost = on;
			_cfg.Save();
			base.TopMost = on;
			try
			{
				SetWindowPos(base.Handle, on ? new IntPtr(-1) : new IntPtr(-2), 0, 0, 0, 0, 3u);
			}
			catch
			{
			}
			Toast(on ? "窗口已置顶，会盖在其他软件上方" : "已取消置顶");
		}

		internal void SetTopmost30(bool on){ SetTopmost(on); }
		internal void SetProtocol30(bool secure){ Protocol276(secure,true); }
		internal void DetectAddress30(){ ShowAddress(Util.LocalIP()); }
		internal void RefreshDevices30(){ RefreshDevices(); }
		internal void UnmountDisk30(){ UnmountZ(); }
		internal string ConnectTarget30(string target)
		{
			if(String.IsNullOrWhiteSpace(target))return "请输入 IP:端口或共享链接";
			_mipBox.Box.Text=target.Trim();
			ManualConnect();
			return "";
		}
		internal string PeerAction30(string ip,int port,string action)
		{
			int index=-1;
			for(int i=0;i<_peers.Count;i++){
				if(String.Equals(_peers[i].Ip,ip,StringComparison.OrdinalIgnoreCase)&&_peers[i].Port==port){index=i;break;}
			}
			if(index<0)return "设备已离线或不在当前列表，请刷新后重试";
			_list.SelectedIndex=index;
			if(action=="remove")RemoveManual();
			else MountSelected();
			return "";
		}

		public void QuitFromApi()
		{
			_quitRequested = true;
			Close();
		}

		private void OnClosing(object s, FormClosingEventArgs e)
		{
			if (!_quitRequested && e.CloseReason != CloseReason.WindowsShutDown && e.CloseReason != CloseReason.ApplicationExitCall)
			{
				e.Cancel = true;
				Hide();
				SetIdle(true);
				if (_trayInit)
				{
					_tray.ShowBalloonTip(2500, "熙俊快传仍在运行", "窗口已收起，共享和文件传输不会中断。双击托盘图标可重新打开界面；右键托盘图标可退出。", ToolTipIcon.Info);
				}
				return;
			}
			Disk272.Closing=true;if(webGuest!=null)webGuest.Stop();
            try {MountManager.UnmountAll(true);}catch{}
            if (addressWatch != null)
			{
				addressWatch.Dispose();
			}
			try
			{
				if (_timer != null)
				{
					_timer.Stop();
				}
			}
			catch
			{
			}
			try
			{
				if (_disco != null)
				{
					_disco.Dispose();
				}
			}
			catch
			{
			}
			try
			{
				if (domainServer != null)
				{
					domainServer.Stop();
				}
			}
			catch
			{
			}
			try
			{
				if (_server != null)
				{
					_server.Stop();
				}
			}
			catch
			{
			}

			if (_trayInit)
			{
				_tray.Visible = false;
				_tray.Dispose();
			}
		}

		private ContextMenuStrip IconOptions()
		{
			ContextMenuStrip contextMenuStrip = new ContextMenuStrip();
			contextMenuStrip.Items.Add("选择自定义图标…", null, delegate
			{
				ChooseIcon9();
			});
			contextMenuStrip.Items.Add("恢复默认图标", null, delegate
			{
				ChangeIcon9(null);
			});
			return contextMenuStrip;
		}

		private void ChooseIcon9()
		{
			using (OpenFileDialog openFileDialog = new OpenFileDialog())
			{
				openFileDialog.Title = "选择客户端与网页图标";
				openFileDialog.Filter = "图标与图片|*.ico;*.png;*.jpg;*.jpeg;*.bmp";
				if (openFileDialog.ShowDialog(this) == DialogResult.OK)
				{
					ChangeIcon9(openFileDialog.FileName);
				}
			}
		}

		private Bitmap HeaderLogo()
		{
			Bitmap bitmap = Branding.Preview(72);
			if (bitmap != null)
			{
				return bitmap;
			}
			using (Icon icon = new Icon(base.Icon, 36, 36))
			{
				return icon.ToBitmap();
			}
		}

		private void ChangeIcon9(string path)
		{
			try
			{
				Branding.Save(path);
				Icon icon = base.Icon;
				Image image = _headIcon.Image;
				base.Icon = AppIcon();
				_tray.Icon = base.Icon;
				_headIcon.Image = HeaderLogo();
				if (image != null)
				{
					image.Dispose();
				}
				if (icon != null && icon != base.Icon)
				{
					icon.Dispose();
				}
				Toast((path == null) ? "已恢复默认图标" : "图标已更新，网页会自动同步");
			}
			catch (Exception)
			{
				Toast("无法保存图标，请检查图片格式、大小和写入权限");
			}
		}

		private void RefreshVisitorButton()
		{
			if (_visitorButton == null)
			{
				return;
			}
			int limit = _cfg.Visitors.Limit;
			string text = "访客 " + _cfg.Visitors.Count + " / " + ((limit == 0) ? "不限" : limit.ToString()) + "   ·   人数上限";
			if (_visitorButton.Text != text)
			{
				_visitorButton.Text = text;
				_visitorButton.Invalidate();
				if (_pwBtn != null)
				{
					LayoutPerm(_cardPerm.Width, _cardPerm.Height);
				}
			}
		}

		private void AddVisitorButton()
		{
			_visitorButton = new RoundedButton
			{
				Font = UiTheme.FB(8.5f),
				Fill = UiTheme.Ghost,
				FillHover = UiTheme.GhostHover
			};
			_visitorButton.AccessibleName = "设置同时访问人数";
			_visitorButton.Click += delegate
			{
				EditVisitorLimit();
			};
			_cardPerm.Controls.Add(_visitorButton);
			RefreshVisitorButton();
		}

		private void EditVisitorLimit()
		{
			Form form = new Form();
			try
			{
				form.Text = "共享访客设置";
				form.StartPosition = FormStartPosition.CenterParent;
				form.FormBorderStyle = FormBorderStyle.FixedDialog;
				Form form2 = form;
				bool maximizeBox = (form.MinimizeBox = false);
				form2.MaximizeBox = maximizeBox;
				form.ShowInTaskbar = false;
				form.Icon = base.Icon;
				form.BackColor = UiTheme.Card;
				form.ForeColor = UiTheme.Text;
				form.Font = UiTheme.F(9.5f);
				form.AutoScaleMode = AutoScaleMode.Dpi;
				TableLayoutPanel tableLayoutPanel = new TableLayoutPanel();
				tableLayoutPanel.AutoSize = true;
				tableLayoutPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
				tableLayoutPanel.ColumnCount = 1;
				tableLayoutPanel.Padding = new Padding(20);
				tableLayoutPanel.Dock = DockStyle.Fill;
				TableLayoutPanel tableLayoutPanel2 = tableLayoutPanel;
				tableLayoutPanel2.Controls.Add(new Label
				{
					Text = "同时访问人数上限",
					Font = UiTheme.FB(12f),
					AutoSize = true
				});
				tableLayoutPanel2.Controls.Add(new Label
				{
					Text = "按来源 IP 计数，主机本机不占名额。0 表示不限。",
					AutoSize = true,
					ForeColor = UiTheme.Sub,
					Margin = new Padding(3, 9, 3, 13)
				});
				NumericUpDown input = new NumericUpDown
				{
					Minimum = 0m,
					Maximum = 9999m,
					Value = _cfg.Visitors.Limit,
					Width = 156,
					BackColor = UiTheme.Input,
					ForeColor = UiTheme.Text,
					Font = UiTheme.F(12f)
				};
				tableLayoutPanel2.Controls.Add(input);
				Label tip = new Label
				{
					Text = "当前在线 " + _cfg.Visitors.Count + " 台",
					ForeColor = UiTheme.Sub,
					AutoSize = true,
					Margin = new Padding(3, 9, 3, 15)
				};
				tableLayoutPanel2.Controls.Add(tip);
				FlowLayoutPanel flowLayoutPanel = new FlowLayoutPanel();
				flowLayoutPanel.AutoSize = true;
				flowLayoutPanel.WrapContents = false;
				FlowLayoutPanel flowLayoutPanel2 = flowLayoutPanel;
				Button button = new Button();
				button.Text = "管理访客";
				button.AutoSize = true;
				button.FlatStyle = FlatStyle.Flat;
				Button button2 = button;
				Button button3 = new Button();
				button3.Text = "取消";
				button3.AutoSize = true;
				button3.DialogResult = DialogResult.Cancel;
				button3.FlatStyle = FlatStyle.Flat;
				Button button4 = button3;
				Button button5 = new Button();
				button5.Text = "保存";
				button5.AutoSize = true;
				button5.FlatStyle = FlatStyle.Flat;
				button5.BackColor = UiTheme.Accent;
				button5.ForeColor = Color.White;
				Button button6 = button5;
				flowLayoutPanel2.Controls.AddRange(new Control[3] { button2, button4, button6 });
				tableLayoutPanel2.Controls.Add(flowLayoutPanel2);
				form.Controls.Add(tableLayoutPanel2);
				form.AcceptButton = button6;
				form.CancelButton = button4;
				form.AutoSize = true;
				form.AutoSizeMode = AutoSizeMode.GrowAndShrink;
				button2.Click += delegate
				{
					if (!_cfg.Running)
					{
						tip.Text = "请先开启共享";
						return;
					}
					try
					{
						Process.Start(new ProcessStartInfo((_server.Tls?"https://":"http://")+"127.0.0.1:" + _server.Port + "/files/#visitors")
						{
							UseShellExecute = true
						});
					}
					catch
					{
						tip.Text = "打开浏览器失败，请使用客户端的打开链接按钮";
					}
				};
				button6.Click += delegate
				{
					try
					{
						_cfg.Visitors.SetLimit((int)input.Value);
						RefreshVisitorButton();
						form.DialogResult = DialogResult.OK;
					}
					catch (Exception ex)
					{
						tip.ForeColor = UiTheme.Danger;
						tip.Text = ((ex is ArgumentException) ? ex.Message : "保存失败，请检查配置目录的写入权限");
					}
				};
				form.Shown += delegate
				{
					input.Focus();
					input.Select(0, input.Text.Length);
				};
				form.ShowDialog(this);
			}
			finally
			{
				if (form != null)
				{
					((IDisposable)form).Dispose();
				}
			}
		}

		internal string DomainLink()
		{
            if(!_server.Tls)return "";
			HttpServer httpServer = domainServer;
			if (httpServer != null)
			{
				return httpServer.Authority;
			}
			return "";
		}

		internal string ShareAuthority()
		{
            if(!_server.Tls)return Util.LocalIP()+":"+_server.Port;
			HttpServer httpServer = domainServer;
			if (httpServer != null)
			{
				return httpServer.Authority;
			}
			return Util.LocalIP() + ":" + _server.Port;
		}

		private void StartDomain(string host, X509Certificate2 cert, int port, bool save)
		{
			if (!DomainName.Usable(cert) || !DomainName.Matches(cert, host))
			{
				throw new IOException("证书不可用或证书的 DNS 名称与域名不匹配。");
			}
			HttpServer httpServer = domainServer;
			HttpServer httpServer2;
			if (httpServer != null && httpServer.Port == port)
			{
				if (httpServer.Domain != host)
				{
					throw new IOException("更换域名请先关闭旧入口。");
				}
				httpServer2 = httpServer;
			}
			else
			{
				HttpServer httpServer3 = new HttpServer();
				httpServer3.Cfg = _cfg;
				httpServer3.Ui = this;
				httpServer3.Cert = cert;
				httpServer3.Tls = true;
				httpServer3.Domain = host;
				httpServer2 = httpServer3;
				if (!httpServer2.Start(port))
				{
					throw new IOException("端口已被占用，请选择另一个端口。");
				}
			}
			try
			{
				if (save)
				{
					File.WriteAllLines(DomainSettings, new string[3]
					{
						host,
						cert.Thumbprint,
						port.ToString()
					});
				}
			}
			catch
			{
				if (httpServer != httpServer2)
				{
					httpServer2.Stop();
				}
				throw;
			}
			httpServer2.Cert = cert;
			domainServer = httpServer2;
			if (httpServer != null && httpServer != httpServer2)
			{
				httpServer.Stop();
			}
		}

		private void RestoreDomain()
		{
			if (!File.Exists(DomainSettings))
			{
				return;
			}
			try
			{
				string[] lines = File.ReadAllLines(DomainSettings);
				int num = int.Parse(lines[2]);
				if (num != 443 && num != 8441)
				{
					throw new IOException();
				}
				X509Certificate2 x509Certificate = DomainName.Available().FirstOrDefault((X509Certificate2 x) => x.Thumbprint == lines[1]);
				if (x509Certificate == null)
				{
					throw new IOException("请重新选择包含私钥的有效证书。");
				}
				StartDomain(lines[0], x509Certificate, num, false);
			}
			catch (Exception ex)
			{
				StartupNotice("域名入口未启用。" + ex.Message + "\n原局域网 IP 入口仍可使用。");
			}
		}

		private void ConfigureDomain()
		{
			if (_server == null || _server.Cert == null)
			{
				Toast("请等待 HTTPS 初始化");
				return;
			}
			try
			{
				X509Certificate2[] certs = DomainName.Available();
				Form form = new Form
				{
					Text = "微信与浏览器 · 局域网 HTTPS 域名",
					StartPosition = FormStartPosition.CenterParent,
					AutoSize = true,
					AutoSizeMode = AutoSizeMode.GrowAndShrink,
					FormBorderStyle = FormBorderStyle.FixedDialog,
					MaximizeBox = false,
					MinimizeBox = false,
					Font = UiTheme.F(9.5f)
				};
				try
				{
					FlowLayoutPanel box = new FlowLayoutPanel
					{
						Padding = new Padding(18),
						AutoSize = true,
						FlowDirection = FlowDirection.TopDown,
						WrapContents = false,
						Dock = DockStyle.Fill
					};
					form.Controls.Add(box);
					Action<string> action = delegate(string t)
					{
						box.Controls.Add(new Label
						{
							Text = t,
							MaximumSize = new Size(465, 0),
							AutoSize = true,
							Margin = new Padding(3, 9, 3, 4)
						});
					};
					action("请先在路由器或内网 DNS 将自己的域名仅解析到 " + Util.LocalIP() + "。手机须在同一局域网，且信任所选域名证书。无需公网转发。");
					action("共享域名（仅填域名）");
					TextBox host = new TextBox
					{
						Width = 460,
						Text = ((domainServer == null) ? "" : domainServer.Domain)
					};
					box.Controls.Add(host);
					action("自动匹配 Windows 现有证书（当前用户和本机）");
					ComboBox list = new ComboBox
					{
						Width = 460,
						DropDownWidth = 640,
						DropDownStyle = ComboBoxStyle.DropDownList
					};
					X509Certificate2[] array = certs;
					foreach (X509Certificate2 x509Certificate in array)
					{
						list.Items.Add(x509Certificate.GetNameInfo(X509NameType.DnsName, false) + "  ·  " + x509Certificate.NotAfter.ToString("yyyy-MM-dd") + "  ·  " + x509Certificate.Thumbprint.Substring(0, 10));
					}
					if (certs.Length > 0)
					{
						list.SelectedIndex = Math.Max(0, Array.FindIndex(certs, (X509Certificate2 c) => domainServer != null && domainServer.Cert.Thumbprint == c.Thumbprint));
					}
					box.Controls.Add(list);
					Label hint = new Label
					{
						MaximumSize = new Size(460, 0),
						AutoSize = true,
						Margin = new Padding(3, 8, 3, 3)
					};
					box.Controls.Add(hint);
					Action match = delegate
					{
						string name = host.Text.Trim();
						int num2 = Array.FindIndex(certs, (X509Certificate2 c) => DomainName.Matches(c, name));
						if (domainServer != null && domainServer.Domain == name)
						{
							num2 = Array.FindIndex(certs, (X509Certificate2 c) => c.Thumbprint == domainServer.Cert.Thumbprint);
						}
						list.SelectedIndex = num2;
						hint.Text = ((certs.Length == 0) ? "未找到带私钥的有效服务器证书。本机自动生成的 IP 证书无法让手机自动信任。" : ((name == "") ? "输入域名后自动选择匹配证书。" : ((num2 < 0) ? "没有与此域名匹配的证书。" : "已匹配域名，请确认手机信任该证书链。")));
					};
					host.TextChanged += delegate
					{
						match();
					};
					match();
					action("专用网络端口（请允许本地子网访问）");
					ComboBox port = new ComboBox
					{
						Width = 210,
						DropDownStyle = ComboBoxStyle.DropDownList
					};
					port.Items.AddRange(new object[2] { "443（标准 HTTPS）", "8441（备用）" });
					port.SelectedIndex = ((domainServer != null && domainServer.Port == 8441) ? 1 : 0);
					box.Controls.Add(port);
					CheckBox agree = new CheckBox
					{
						AutoSize = true,
						Text = "我已确认此域名通过内网 DNS 指向本机，无公网代理或转发",
						Margin = new Padding(3, 14, 3, 8)
					};
					box.Controls.Add(agree);
					FlowLayoutPanel flowLayoutPanel = new FlowLayoutPanel();
					flowLayoutPanel.AutoSize = true;
					flowLayoutPanel.WrapContents = false;
					FlowLayoutPanel flowLayoutPanel2 = flowLayoutPanel;
					Button button = new Button();
					button.Text = "启用并复制链接";
					button.AutoSize = true;
					Button button2 = button;
					Button button3 = new Button();
					button3.Text = "关闭域名入口";
					button3.AutoSize = true;
					Button button4 = button3;
					Button button5 = new Button();
					button5.Text = "取消";
					button5.DialogResult = DialogResult.Cancel;
					button5.AutoSize = true;
					Button button6 = button5;
					flowLayoutPanel2.Controls.AddRange(new Control[3] { button2, button4, button6 });
					box.Controls.Add(flowLayoutPanel2);
					form.CancelButton = button6;
					button2.Click += delegate
					{
						if (list.SelectedIndex < 0 || !agree.Checked)
						{
							MessageBox.Show("请先选择域名证书并确认局域网解析。");
							return;
						}
						try
						{
							StartDomain(host.Text.Trim().ToLowerInvariant(), certs[list.SelectedIndex], (port.SelectedIndex == 0) ? 443 : 8441, true);
							ShowAddress(Util.LocalIP());
							Clipboard.SetText(_addrBox.Box.Text);
							form.Close();
							Toast("已复制 HTTPS 域名链接");
						}
						catch (Exception ex2)
						{
							MessageBox.Show(ex2.Message);
						}
					};
					button4.Click += delegate
					{
						try
						{
							if (File.Exists(DomainSettings))
							{
								File.Delete(DomainSettings);
							}
							HttpServer httpServer = domainServer;
							domainServer = null;
							if (httpServer != null)
							{
								httpServer.Stop();
							}
							ShowAddress(Util.LocalIP());
							form.Close();
						}
						catch (Exception ex2)
						{
							MessageBox.Show(ex2.Message);
						}
					};
					form.ShowDialog(this);
				}
				finally
				{
					if (form != null)
					{
						((IDisposable)form).Dispose();
					}
				}
			}
			catch (Exception ex)
			{
				MessageBox.Show(ex.Message);
			}
		}
	}
	internal class MinimizeOverlay : Form
	{
		private const int Total = 16;

		private Bitmap _snap;

		private Rectangle _from;

		private Rectangle _to;

		private Action _done;

		private System.Windows.Forms.Timer _t;

		private int _frame;

		[DllImport("user32.dll")]
		private static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);

		public MinimizeOverlay(Bitmap snap, Rectangle from, Rectangle to, Action done)
		{
			_snap = snap;
			_from = from;
			_to = to;
			_done = done;
			base.FormBorderStyle = FormBorderStyle.None;
			base.ShowInTaskbar = false;
			base.StartPosition = FormStartPosition.Manual;
			base.TopMost = true;
			BackColor = UiTheme.BgBot;
			DoubleBuffered = true;
			SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
			base.Bounds = from;
			try
			{
				base.Opacity = 0.99;
			}
			catch
			{
			}
			try
			{
				base.Region = new Region(Rx.Round(new Rectangle(0, 0, base.Width, base.Height), 14));
			}
			catch
			{
			}
		}

		public void Play()
		{
			_t = new System.Windows.Forms.Timer();
			_t.Interval = 14;
			_t.Tick += delegate
			{
				Step();
			};
			_t.Start();
		}

		private void Step()
		{
			_frame++;
			float num = Math.Min(1f, (float)_frame / 16f);
			float num2 = 1f - (float)Math.Pow(1f - num, 3.0);
			int num3 = (int)((float)_from.X + (float)(_to.X - _from.X) * num2);
			int num4 = (int)((float)_from.Y + (float)(_to.Y - _from.Y) * num2);
			int val = (int)((float)_from.Width + (float)(_to.Width - _from.Width) * num2);
			int val2 = (int)((float)_from.Height + (float)(_to.Height - _from.Height) * num2);
			try
			{
				SetWindowPos(base.Handle, IntPtr.Zero, num3, num4, Math.Max(10, val), Math.Max(10, val2), 276u);
			}
			catch
			{
			}
			try
			{
				base.Opacity = Math.Max(0.0, 1.0 - 1.15 * (double)num2);
			}
			catch
			{
			}
			if (num >= 1f)
			{
				Finish();
			}
		}

		private void Finish()
		{
			try
			{
				if (_t != null)
				{
					_t.Stop();
					_t.Dispose();
					_t = null;
				}
			}
			catch
			{
			}
			try
			{
				Close();
			}
			catch
			{
			}
			try
			{
				if (_snap != null)
				{
					_snap.Dispose();
					_snap = null;
				}
			}
			catch
			{
			}
			if (_done != null)
			{
				Action done = _done;
				_done = null;
				done();
			}
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			Graphics graphics = e.Graphics;
			if (_snap != null)
			{
				graphics.InterpolationMode = InterpolationMode.HighQualityBilinear;
				graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
				graphics.DrawImage(_snap, new Rectangle(0, 0, base.Width, base.Height));
				return;
			}
			using (SolidBrush brush = new SolidBrush(UiTheme.BgBot))
			{
				graphics.FillRectangle(brush, base.ClientRectangle);
			}
		}
	}
	internal static class FileActions
	{
		private sealed class Record
		{
			internal string Op;

			internal string Original;

			internal string Current;

			internal string Physical;

			internal string Before;

			internal string Id;

			internal string Ip;

			internal Dictionary<string, string> Copies;

			internal DateTime Time = DateTime.UtcNow;
		}

		private class Ticket
		{
			internal string Code;

			internal DateTime End;

			internal int Left;

			internal List<object> Paths;

			internal string[] Originals;
		}

		private class Part
		{
			internal string Ip;

			internal string Path;

			internal string Dest;

			internal string Label;

			internal DateTime Used;

			internal DateTime Start = DateTime.UtcNow;

			internal DateTime Sample = DateTime.UtcNow;

			internal long Bytes;

			internal long Previous;

			internal long Rate;

			internal void Received(int n)
			{
				DateTime utcNow = DateTime.UtcNow;
				Bytes += n;
				Used = utcNow;
				double totalSeconds = (utcNow - Sample).TotalSeconds;
				if (totalSeconds >= 0.5)
				{
					Rate = (long)((double)(Bytes - Previous) / totalSeconds);
					Previous = Bytes;
					Sample = utcNow;
				}
			}
		}

		internal sealed class Challenge : IOException
		{
			internal readonly string Kind;

			internal readonly string Id;

			internal readonly string Label;

			internal Challenge(string kind, string id, string label)
				: base((kind == "login") ? "需要已授权的共享账号" : "请输入访问密码")
			{
				Kind = kind;
				Id = id;
				Label = label;
			}

			internal string Json()
			{
				return "{\"ok\":false,\"need\":" + Q(Kind) + ",\"id\":" + Q(Id) + ",\"label\":" + Q(Label) + ",\"error\":" + Q(Message) + "}";
			}
		}

		private sealed class Rule
		{
			internal string Id = Guid.NewGuid().ToString("N");

			internal string Hash = "";

			internal string[] Users = new string[0];
		}

		private sealed class Session
		{
			internal string Ip;

			internal string User = "";

			internal bool Global;

			internal DateTime Last = DateTime.UtcNow;

			internal Dictionary<string, HashSet<string>> Grants = new Dictionary<string, HashSet<string>>();

			internal Dictionary<string, string> Pending = new Dictionary<string, string>();

			internal void Allow(string action, string id)
			{
				HashSet<string> value;
				if (!Grants.TryGetValue(action, out value))
				{
					if (Grants.Count >= 512)
					{
						Grants.Remove(Grants.Keys.First());
					}
					value = (Grants[action] = new HashSet<string>());
				}
				value.Add(id);
			}

			internal bool Has(string action, string id)
			{
				HashSet<string> value;
				if (action != null && Grants.TryGetValue(action, out value))
				{
					return value.Contains(id);
				}
				return false;
			}
		}

		private static readonly Dictionary<string, Record> journal = new Dictionary<string, Record>();

		internal static string RulesFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "LanDisk", "rights12.json");

		private static Dictionary<string, object> rules;

		private static readonly object ruleLock = new object();

		private static Dictionary<string, Ticket> tickets = new Dictionary<string, Ticket>();

		private static Dictionary<string, Part> parts = new Dictionary<string, Part>();

		private static readonly System.Threading.Timer cleanup = new System.Threading.Timer(delegate
		{
			lock (parts)
			{
				string[] array = parts.Keys.ToArray();
				foreach (string key in array)
				{
					try
					{
						Part part = parts[key];
						if (part.Used < DateTime.UtcNow.AddHours(-2.0))
						{
							File.Delete(part.Path);
							parts.Remove(key);
						}
					}
					catch
					{
					}
				}
			}
		}, null, 600000, 600000);

		private static readonly object accessLock = new object();

		private static readonly Dictionary<string, Session> sessions = new Dictionary<string, Session>();

		private static readonly Dictionary<string, DateTime> retry = new Dictionary<string, DateTime>();

		private static Dictionary<string, string> users;

		private static Dictionary<string, Rule> locks;

		private static string Store
		{
			get
			{
				return Path.Combine(Path.GetDirectoryName(RulesFile), "access-v1.bin");
			}
		}

		[DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
		private static extern uint GetCompressedFileSizeW(string path, out uint high);

		private static string Q(string s)
		{
			return MiniJson.Q(s);
		}

		private static string Read(Dictionary<string, object> b, string key)
		{
			object value;
			if (!b.TryGetValue(key, out value))
			{
				return "";
			}
			return (value as string) ?? "";
		}

		private static void Check(string part)
		{
			if (string.IsNullOrWhiteSpace(part) || part.EndsWith(".") || part.EndsWith(" ") || part.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
			{
				throw new IOException("名称无效，请检查特殊字符和末尾空格");
			}
		}

		internal static bool RecycleFolder(string path)
		{
			if (Path.GetFileName(path).Equals("$Recycle.Bin", StringComparison.OrdinalIgnoreCase))
			{
				return string.Equals(Path.GetDirectoryName(path), Path.GetPathRoot(path), StringComparison.OrdinalIgnoreCase);
			}
			return false;
		}

		private static void Plain(string path)
		{
			if (RecycleFolder(path))
			{
				throw new IOException("禁止操作主机回收站");
			}
			if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
			{
				throw new IOException("不支持链接目录或文件");
			}
		}

		public static string Resolve(Config c, string rel)
		{
			string[] array = rel.Split('/');
			string[] array2 = array;
			foreach (string part in array2)
			{
				Check(part);
			}
			string value;
			if (!Dav.RootMap(c).TryGetValue(array[0], out value))
			{
				throw new IOException("共享目录不存在");
			}
			Plain(value);
			foreach (string item in array.Skip(1))
			{
				value = Path.Combine(value, item);
				Plain(value);
			}
			return Path.GetFullPath(value);
		}

		private static void Walk(string src, string name, Action<string, string, bool> visit)
		{
			Plain(src);
			bool flag = Directory.Exists(src);
			visit(src, name, flag);
			if (!flag)
			{
				return;
			}
			foreach (string item in Directory.EnumerateFileSystemEntries(src))
			{
				if (!RecycleFolder(item))
				{
					Walk(item, name + "/" + Path.GetFileName(item), visit);
				}
			}
		}

		private static bool CanReadSearch30(HttpCtx c, string path)
		{
			try
			{
				Demand(c, path);
				return true;
			}
			catch
			{
				return false;
			}
		}

		private static string VirtualRelative30(string root, string full)
		{
			root = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
			full = Path.GetFullPath(full);
			if (full.Length <= root.Length + 1) return "";
			return full.Substring(root.Length + 1).Replace('\\', '/');
		}

		internal static string Search30(HttpCtx c, Dictionary<string, object> b, string src)
		{
			string q = Read(b, "q").Trim();
			string scope = (src ?? "").Replace('\\', '/').Trim('/');
			if (q.Length == 0) return "{\"ok\":true,\"files\":[],\"truncated\":false}";
			if (q.Length > 128) q = q.Substring(0, 128);

			var roots = new List<KeyValuePair<string, string>>();
			if (scope.Length > 0)
			{
				string physical = Resolve(c.Cfg, scope);
				Demand(c, physical);
				roots.Add(new KeyValuePair<string, string>(scope, physical));
			}
			else
			{
				foreach (var kv in Dav.RootMap(c.Cfg))
				{
					try
					{
						Demand(c, kv.Value);
						roots.Add(kv);
					}
					catch { }
				}
			}

			const int maxResults = 300;
			const int maxVisited = 120000;
			int results = 0, visited = 0;
			bool truncated = false;
			var sb = new StringBuilder();
			foreach (var rootPair in roots)
			{
				if (results >= maxResults) { truncated = true; break; }
				var pending = new Stack<KeyValuePair<string, string>>();
				pending.Push(rootPair);
				while (pending.Count > 0 && results < maxResults && visited < maxVisited)
				{
					var current = pending.Pop();
					string prefix = current.Key, dir = current.Value;
					if (!Directory.Exists(dir) || !CanReadSearch30(c, dir)) continue;
					IEnumerable<FileSystemInfo> entries;
					try { entries = new DirectoryInfo(dir).EnumerateFileSystemInfos(); }
					catch { continue; }

					foreach (FileSystemInfo info in entries)
					{
						if (results >= maxResults || visited >= maxVisited) { truncated = true; break; }
						visited++;
						try
						{
							if (RecycleFolder(info.FullName)) continue;
							if ((info.Attributes & FileAttributes.ReparsePoint) != 0) continue;
							bool isDir = info is DirectoryInfo;
							string rel = VirtualRelative30(rootPair.Value, info.FullName);
							if (rel.Length == 0) continue;
							if (info.Name.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 && CanReadSearch30(c, info.FullName))
							{
								if (results > 0) sb.Append(",");
								string parentRel = "";
								int slash = rel.LastIndexOf('/');
								if (slash >= 0) parentRel = rel.Substring(0, slash);
								string parentVirtual = prefix + (parentRel.Length > 0 ? "/" + parentRel : "");
								long size = isDir ? 0L : ((FileInfo)info).Length;
								var time = info.LastWriteTimeUtc;
								sb.Append("{\"name\":").Append(Q(info.Name))
									.Append(",\"path\":").Append(Q(prefix + "/" + rel))
									.Append(",\"parent\":").Append(Q(parentVirtual))
									.Append(",\"dir\":").Append(isDir ? "true" : "false")
									.Append(",\"size\":").Append(size)
									.Append(",\"time\":").Append(time.Ticks)
									.Append(",\"date\":").Append(Q(time.ToLocalTime().ToString("yyyy-MM-dd HH:mm")))
									.Append("}");
								results++;
							}
							if (isDir) pending.Push(new KeyValuePair<string, string>(prefix, info.FullName));
						}
						catch { }
					}
				}
				if (visited >= maxVisited) truncated = true;
			}
			return "{\"ok\":true,\"files\":[" + sb + "],\"count\":" + results + ",\"truncated\":" + (truncated ? "true" : "false") + "}";
		}

		private static string Info(string p, string rel)
		{
			bool flag = Directory.Exists(p);
			long size = 0L;
			long allocated = 0L;
			long count = 0L;
			Walk(p, "", delegate(string f, string n, bool d)
			{
				if (!d)
				{
					count++;
					size += new FileInfo(f).Length;
					uint high;
					uint compressedFileSizeW = GetCompressedFileSizeW(f, out high);
					allocated += ((compressedFileSizeW == uint.MaxValue && Marshal.GetLastWin32Error() != 0) ? new FileInfo(f).Length : ((long)(((ulong)high << 32) + compressedFileSizeW)));
				}
			});
			FileAttributes attributes = File.GetAttributes(p);
			return "{\"ok\":true,\"data\":{" + Q("名称") + ":" + Q(rel.Split('/').Last()) + ",\"类型\":" + Q(flag ? "文件夹" : (Path.GetExtension(p).TrimStart('.').ToUpperInvariant() + " 文件")) + ",\"共享位置\":" + Q("/" + rel) + ",\"大小\":" + Q(Pages.HumanSize(size)) + ",\"磁盘占用估算\":" + Q(Pages.HumanSize(allocated)) + ",\"文件数量\":" + Q(count.ToString()) + ",\"创建时间\":" + Q(File.GetCreationTime(p).ToString("yyyy-MM-dd HH:mm:ss")) + ",\"修改时间\":" + Q(File.GetLastWriteTime(p).ToString("yyyy-MM-dd HH:mm:ss")) + ",\"访问时间\":" + Q(File.GetLastAccessTime(p).ToString("yyyy-MM-dd HH:mm:ss")) + ",\"属性\":" + Q((((attributes & FileAttributes.ReadOnly) != 0) ? "只读" : "非只读") + (((attributes & FileAttributes.Hidden) != 0) ? " · 隐藏" : " · 可见")) + "}}";
		}

        private static string LocalFolder(HttpCtx c,string path)
        {
            if(!DesktopAllowed(c))throw new IOException("仅共享主机本机可选择本地目录");
            if(String.IsNullOrWhiteSpace(path)||!Lan.LocalPath(path)||!Directory.Exists(path))
                throw new IOException("请指定已有的本机文件夹或磁盘");
            string dir=new DirectoryInfo(path).FullName;
            AccessKey(dir);
            Demand(c,dir);
            return dir;
        }

        private static string FolderList(HttpCtx c, Dictionary<string,object> b)
        {
            if(!DesktopAllowed(c))throw new IOException("仅共享主机本机可选择本地目录");
            string desktop=Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            string docs=Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            string downloads=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads");
            var places=new List<string>();
            Action<string,string> add=delegate(string name,string folder){
                if(!String.IsNullOrEmpty(folder)&&Lan.LocalPath(folder)&&Directory.Exists(folder))
                    places.Add("["+Q(name)+","+Q(folder)+"]");
            };
            add("桌面",desktop);add("下载",downloads);add("文档",docs);
            foreach(var root in Environment.GetLogicalDrives())add(root,root);
            string path=Read(b,"dst");
            if(path=="")path=desktop;
            string parent=null,error="";
            var dirs=new List<string>();
            try{
                path=LocalFolder(c,path);
                var info=new DirectoryInfo(path);
                parent=info.Parent==null?null:info.Parent.FullName;
                foreach(var child in info.EnumerateDirectories()){
                    try{
                        if((child.Attributes&(FileAttributes.System|FileAttributes.Hidden|FileAttributes.ReparsePoint))==0&&!RecycleFolder(child.FullName))
                            dirs.Add(child.Name);
                    }catch(UnauthorizedAccessException){}catch(IOException){}
                }
                dirs.Sort(StringComparer.CurrentCultureIgnoreCase);
            }catch(UnauthorizedAccessException){error="没有权限打开这个目录，请改选其他位置。";}
             catch(IOException){error="无法打开该位置，请检查路径或选择其他本机目录。";}
             catch(ArgumentException){error="路径格式不正确。";}
             catch(NotSupportedException){error="请使用本机磁盘路径。";}
            return "{\"ok\":true,\"path\":"+Q(path)+",\"parent\":"+Q(parent??"")+",\"places\":["+
                String.Join(",",places.ToArray())+"],\"dirs\":["+String.Join(",",dirs.Select(Q).ToArray())+"],\"message\":"+Q(error)+"}";
        }

        private static string PickLocalFolder(HttpCtx c)
        {
            if(!DesktopAllowed(c))throw new IOException("只有共享主机本机能选择本地目录");
            if(c.Ui==null||c.Ui.IsDisposed)throw new IOException("主机窗口不可用");
            Func<string> show=delegate{
                using(var dlg=new FolderBrowserDialog{Description="选择保存位置",ShowNewFolderButton=true}){
                    return dlg.ShowDialog(c.Ui)==DialogResult.OK?dlg.SelectedPath:"";
                }
            };
            string picked="";
            if(c.Ui.InvokeRequired){
                try{picked=(string)c.Ui.Invoke(show);}
                catch(Exception){picked="";}
            }else{
                picked=show();
            }
            if(String.IsNullOrEmpty(picked))return "{\"ok\":true,\"path\":\"\"}";
            picked=LocalFolder(c,picked);
            return "{\"ok\":true,\"path\":"+Q(picked)+"}";
        }

        static string NormShare276(string p){
            if(String.IsNullOrWhiteSpace(p))return "";
            try{p=Path.GetFullPath(p.Trim());}catch{return p.Trim().TrimEnd('\\');}
            if(p.Length==3&&p[1]==':')return p.Substring(0,2);
            return p.TrimEnd('\\');
        }

        static string HostState276(HttpCtx c){
            var cfg=c.Cfg;
            var shares=cfg.Folders();
            var server=(c.Ui==null?null:c.Ui.Tag as HttpServer);
            bool tls=server==null||server.Tls;
            int port=server==null?8422:server.Port;
            string authority=c.Ui==null?(Util.LocalIP()+":"+port):c.Ui.ShareAuthority();
            var peers=c.Ui==null?new List<PeerItem>():c.Ui.CurrentPeers();
            var sb=new StringBuilder();
            sb.Append("{\"ok\":true,\"running\":").Append(cfg.Running?"true":"false")
              .Append(",\"write\":").Append(cfg.AllowWrite?"true":"false")
              .Append(",\"passwordSet\":").Append(cfg.Password==""?"false":"true")
              .Append(",\"autostart\":").Append(Autostart.IsSet()?"true":"false")
              .Append(",\"topmost\":").Append(cfg.Topmost?"true":"false")
              .Append(",\"mounted\":").Append(Disk272.Count>0?"true":"false")
              .Append(",\"mountedDrive\":").Append(Q(Disk272.First??""))
              .Append(",\"mountNonce\":").Append(c.Ui==null?0:c.Ui.MountNonce30)
              .Append(",\"mountPhase\":").Append(Q(c.Ui==null?"idle":c.Ui.MountPhase30))
              .Append(",\"mountMessage\":").Append(Q(c.Ui==null?"":c.Ui.MountMessage30))
              .Append(",\"mountDetail\":").Append(Q(c.Ui==null?"":c.Ui.MountDetail30))
              .Append(",\"ip\":").Append(Q(Util.LocalIP()))
              .Append(",\"port\":").Append(port)
              .Append(",\"tls\":").Append(tls?"true":"false")
              .Append(",\"authority\":").Append(Q(authority))
              .Append(",\"url\":").Append(Q((tls?"https://":"http://")+authority+"/files/"))
              .Append(",\"visitors\":").Append(cfg.Visitors.Count)
              .Append(",\"visitorLimit\":").Append(cfg.Visitors.Limit)
              .Append(",\"lastIp\":").Append(Q(cfg.LastIp??""))
              .Append(",\"shares\":[").Append(String.Join(",",shares.Select(Q).ToArray())).Append("]")
              .Append(",\"manual\":[").Append(String.Join(",",cfg.Manual.Select(Q).ToArray())).Append("]")
              .Append(",\"peers\":[");
            for(int i=0;i<peers.Count;i++){
                var p=peers[i];
                if(i>0)sb.Append(",");
                bool peerSharing33=p.Online&&p.Sharing&&p.ServiceRunning;
                sb.Append("{\"name\":").Append(Q(p.Name)).Append(",\"ip\":").Append(Q(p.Ip))
                  .Append(",\"port\":").Append(p.Port)
                  .Append(",\"share\":").Append(Q(peerSharing33?p.Share:""))
                  .Append(",\"online\":").Append(p.Online?"true":"false")
                  .Append(",\"running\":").Append((p.Online&&p.ServiceRunning)?"true":"false")
                  .Append(",\"sharing\":").Append(peerSharing33?"true":"false")
                  .Append(",\"manual\":").Append(p.Manual?"true":"false")
                  .Append(",\"plain\":").Append(p.Plain276?"true":"false").Append("}");
            }
            sb.Append("]}");
            return sb.ToString();
        }

        private static string PickShareFolder276(HttpCtx c){
            if(!DesktopAllowed(c))throw new IOException("只有共享主机本机能选择目录");
            if(c.Ui==null||c.Ui.IsDisposed)throw new IOException("主机窗口不可用");
            Func<string> show=delegate{
                using(var dlg=new FolderBrowserDialog{Description="选择要共享的文件夹（可重复添加多个）",ShowNewFolderButton=true}){
                    return dlg.ShowDialog(c.Ui)==DialogResult.OK?dlg.SelectedPath:"";
                }
            };
            string picked="";
            if(c.Ui.InvokeRequired){
                try{picked=(string)c.Ui.Invoke(show);}catch(Exception){picked="";}
            }else picked=show();
            if(String.IsNullOrEmpty(picked))return "{\"ok\":true,\"path\":\"\"}";
            if(!Lan.LocalPath(picked)||!Directory.Exists(picked))throw new IOException("仅支持本机已有文件夹或磁盘");
            return "{\"ok\":true,\"path\":"+Q(Path.GetFullPath(picked))+"}";
        }

        private static string AddShare276(HttpCtx c,Dictionary<string,object> b){
            if(!DesktopAllowed(c))throw new IOException("只有共享主机能修改共享目录");
            string path=Read(b,"path");
            if(String.IsNullOrWhiteSpace(path)||!Lan.LocalPath(path)||!Directory.Exists(path))throw new IOException("共享目录不存在或不是本机路径");
            path=Path.GetFullPath(path);
            var list=c.Cfg.Folders();
            string target=NormShare276(path);
            if(list.Any(x=>String.Equals(NormShare276(x),target,StringComparison.OrdinalIgnoreCase)))throw new IOException("这个目录已经在共享列表里");
            list.Add(path);
            c.Cfg.SetFolders(list);c.Cfg.Save();
            c.Ui.InvokeIfRequired(delegate{c.Ui.RefreshState();});
            return HostState276(c);
        }

        private static string RemoveShare276(HttpCtx c,Dictionary<string,object> b){
            if(!DesktopAllowed(c))throw new IOException("只有共享主机能修改共享目录");
            string path=NormShare276(Read(b,"path"));
            var list=c.Cfg.Folders();
            int removed=list.RemoveAll(x=>String.Equals(NormShare276(x),path,StringComparison.OrdinalIgnoreCase));
            if(removed==0)throw new IOException("未找到要移除的共享目录");
            c.Cfg.SetFolders(list);c.Cfg.Save();
            c.Ui.InvokeIfRequired(delegate{c.Ui.RefreshState();});
            return HostState276(c);
        }

        private static string OpenShare276(HttpCtx c,Dictionary<string,object> b){
            if(!DesktopAllowed(c))throw new IOException("只有共享主机能打开目录");
            string path=Read(b,"path");
            if(!Directory.Exists(path))throw new IOException("目录不存在");
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("explorer.exe","\""+path+"\""){UseShellExecute=true});
            return "{\"ok\":true}";
        }

        private static string HostOptions276(HttpCtx c,Dictionary<string,object> b){
            if(!DesktopAllowed(c))throw new IOException("只有共享主机能修改设置");
            var cfg=c.Cfg;
            object v;
            if(b.TryGetValue("write",out v)&&v is bool)cfg.AllowWrite=(bool)v;
            if(b.ContainsKey("password")){
                cfg.Password=(Read(b,"password")??"").Trim();
                FileActions.ClearGlobalSessions();
            }
            if(b.TryGetValue("running",out v)&&v is bool){
                cfg.Running=(bool)v;
                if(!cfg.Running){cfg.Visitors.Stop();Disk272.Release(false,true);}
            }
            if(b.TryGetValue("autostart",out v)&&v is bool){
                string err;
                if(!Autostart.Set((bool)v,out err))throw new IOException(err);
                cfg.Autostart=(bool)v;
            }
            if(b.TryGetValue("topmost",out v)&&v is bool){
                bool top=(bool)v;
                c.Ui.InvokeIfRequired(delegate{c.Ui.SetTopmost30(top);});
            }
            if(b.ContainsKey("visitorLimit")){
                int limit=Convert.ToInt32(b["visitorLimit"]);
                cfg.Visitors.SetLimit(limit);
            }
            cfg.Save();
            c.Ui.InvokeIfRequired(delegate{c.Ui.RefreshState();});
            return HostState276(c);
        }

        private static string OpenNative30(HttpCtx c){
            if(!DesktopAllowed(c))throw new IOException("只有共享主机能打开本机设置");
            c.Ui.InvokeIfRequired(delegate{c.Ui.ShowNativeAdvanced30();});
            return "{\"ok\":true}";
        }

        private static T UiCall30<T>(HttpCtx c,Func<T> fn){
            if(c.Ui==null||c.Ui.IsDisposed)throw new IOException("主机窗口尚未就绪");
            if(c.Ui.InvokeRequired)return (T)c.Ui.Invoke(fn);
            return fn();
        }
        private static void UiCall30(HttpCtx c,MethodInvoker fn){
            if(c.Ui==null||c.Ui.IsDisposed)throw new IOException("主机窗口尚未就绪");
            if(c.Ui.InvokeRequired)c.Ui.Invoke(fn);else fn();
        }

        private static string HostProtocol30(HttpCtx c,Dictionary<string,object> b){
            if(!DesktopAllowed(c))throw new IOException("只有共享主机能修改协议");
            object sv;
            bool secure=!b.TryGetValue("secure",out sv)||!(sv is bool)||(bool)sv;
            object cv;
            if(!secure&&b.TryGetValue("confirmed",out cv)&&cv is bool&&!(bool)cv)
                throw new IOException("已取消明文 HTTP 切换");
            UiCall30(c,delegate{c.Ui.SetProtocol30(secure);});
            return HostState276(c);
        }

        private static string HostDetect30(HttpCtx c){
            if(!DesktopAllowed(c))throw new IOException("只有共享主机能检测 IP");
            UiCall30(c,delegate{c.Ui.DetectAddress30();});
            return HostState276(c);
        }

        private static string HostOpenUrl30(HttpCtx c,Dictionary<string,object> b){
            if(!DesktopAllowed(c))throw new IOException("只有共享主机能打开本机链接");
            string url=Read(b,"url");
            Uri u;
            if(!Uri.TryCreate(url,UriKind.Absolute,out u)||(u.Scheme!="http"&&u.Scheme!="https"))
                throw new IOException("链接格式不正确");
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url){UseShellExecute=true});
            return "{\"ok\":true}";
        }

        private static string HostRefreshPeers30(HttpCtx c){
            if(!DesktopAllowed(c))throw new IOException("只有共享主机能刷新设备");
            UiCall30(c,delegate{c.Ui.RefreshDevices30();});
            return HostState276(c);
        }

        private static string HostConnect30(HttpCtx c,Dictionary<string,object> b){
            if(!DesktopAllowed(c))throw new IOException("只有共享主机能连接设备");
            string target=Read(b,"target");
            if(String.IsNullOrWhiteSpace(target)){
                string ip=Read(b,"ip");
                int port=8422;
                object pv;
                if(b.TryGetValue("port",out pv))port=Convert.ToInt32(pv);
                target=ip+":"+port;
            }
            string err=UiCall30(c,delegate{return c.Ui.ConnectTarget30(target);});
            if(!String.IsNullOrEmpty(err))throw new IOException(err);
            return "{\"ok\":true,\"accepted\":true}";
        }

        private static string HostPeerAction30(HttpCtx c,Dictionary<string,object> b){
            if(!DesktopAllowed(c))throw new IOException("只有共享主机能操作设备");
            string ip=Read(b,"ip");
            int port=Convert.ToInt32(b.ContainsKey("port")?b["port"]:8422);
            string action=Read(b,"action");
            string err=UiCall30(c,delegate{return c.Ui.PeerAction30(ip,port,action);});
            if(!String.IsNullOrEmpty(err))throw new IOException(err);
            return action=="remove"?HostState276(c):"{\"ok\":true,\"accepted\":true}";
        }

        private static string HostUnmount30(HttpCtx c){
            if(!DesktopAllowed(c))throw new IOException("只有共享主机能取消挂载");
            Dav.ClearRuntimeRoots30();
            System.Threading.Tasks.Task.Run(delegate{
                try{MountManager.UnmountAll(true);}
                catch{}
                try{Disk272.Release(true,true);}
                catch{}
            });
            return "{\"ok\":true,\"accepted\":true}";
        }

        private static string HostOpenDisk30(HttpCtx c){
            if(!DesktopAllowed(c))throw new IOException("只有共享主机能打开共享盘");
            string drive=Disk272.First;
            if(String.IsNullOrEmpty(drive))throw new IOException("当前没有已挂载的共享盘");
            System.Diagnostics.Process.Start(drive+"\\");
            return "{\"ok\":true}";
        }

        private static string AttachRemoteRoot30(HttpCtx c,Dictionary<string,object> b){
            if(!DesktopAllowed(c))throw new IOException("只有共享主机能映射远程目录");
            string key=Read(b,"key");
            if(!System.Text.RegularExpressions.Regex.IsMatch(key??"",@"^r30-[A-Za-z0-9_.-]{1,90}$"))throw new IOException("远程目录标识无效");
            string drive=Disk272.First;
            if(String.IsNullOrEmpty(drive))throw new IOException("远程共享尚未挂载");
            drive=drive.TrimEnd('\\');
            string root=drive+Path.DirectorySeparatorChar;
            if(!Directory.Exists(root))throw new IOException("挂载盘当前不可访问");
            Dav.SetRuntimeRoot30(key,root);
            return "{\"ok\":true,\"key\":"+Q(key)+",\"path\":"+Q(root)+"}";
        }

        private static string DetachRemoteRoot30(HttpCtx c,Dictionary<string,object> b){
            if(!DesktopAllowed(c))throw new IOException("只有共享主机能移除远程目录");
            string key=Read(b,"key");
            if(String.IsNullOrWhiteSpace(key))Dav.ClearRuntimeRoots30();
            else Dav.RemoveRuntimeRoot30(key);
            return "{\"ok\":true}";
        }

        private static string QuitApp30(HttpCtx c){
            if(!DesktopAllowed(c))throw new IOException("只有本机桌面端可以退出程序");
            if(c.Ui==null||c.Ui.IsDisposed)return "{\"ok\":true}";
            c.Ui.InvokeIfRequired(delegate{
                c.Ui.BeginInvoke((Action)delegate{
                    try{c.Ui.QuitFromApi();}catch{}
                });
            });
            return "{\"ok\":true}";
        }

        private static string SelectedParent(HttpCtx c,Dictionary<string,object> b,string[] sources)
        {
            string parent=LocalFolder(c,Read(b,"dst"));
            if(sources.Any(p=>Inside(Key(parent),Key(p))))
                throw new IOException("不能保存在源文件夹或它的子目录中，请另选位置");
            string child=Read(b,"newFolder");
            if(child!=""){
                Check(child);
                parent=Path.Combine(parent,child);
                if(Directory.Exists(parent)||File.Exists(parent))throw new IOException("已有同名项目，请改名或直接打开已有目录");
                Demand(c,parent);
                Directory.CreateDirectory(parent);
                parent=LocalFolder(c,parent);
            }
            return parent;
        }

        internal static bool DesktopAllowed(HttpCtx c)
        {
            if (c.Ui == null || !VisitorGate.Admin(c) || c.Req.Header("Sec-Fetch-Site","same-origin")!="same-origin") return false;
            if (VisitorGate.IsLocalRequest(c)) return true;
            string host=c.Req.Header("Host","");
            return (c.Req.RemoteIp==c.Req.LocalIp &&
                    (host==c.Req.LocalIp+":"+c.LocalPortStr || (c.Req.LocalIp=="127.0.0.1" && host=="localhost:"+c.LocalPortStr)) &&
                    c.Req.Header("Origin","")=="http://"+host);
        }

        private static string PrepareLocation(string[] sources, string parent)
        {
            if (String.IsNullOrWhiteSpace(parent) || !Lan.LocalPath(parent) || !Directory.Exists(parent))
                throw new IOException("请选择现有的本机文件夹或磁盘，也可以在网页中新建文件夹。");
            parent=Path.GetFullPath(parent);
            string key=AccessKey(parent);
            if(sources.Any(p=>Inside(key,Key(p))))
                throw new IOException("不能保存在源文件夹或其子目录中，请另选位置。");
            string stage=Path.Combine(parent,".qs-"+Guid.NewGuid().ToString("N").Substring(0,16));
            if (Directory.Exists(stage) || File.Exists(stage)) throw new IOException("请重新确认保存位置。");
            Directory.CreateDirectory(stage);
            return stage;
        }

        internal static string PublishLocal(string staged,string parent,string name,bool directory)
        {
            Check(name);
            string ext=directory?"":Path.GetExtension(name);
            string stem=name.Substring(0,name.Length-ext.Length);
            for(int i=1;i<=9999;i++)
            {
                string dest=Path.Combine(parent,i==1?name:stem+" ("+i+")"+ext);
                if(File.Exists(dest)||Directory.Exists(dest))continue;
                try
                {
                    if(directory)Directory.Move(staged,dest);
                    else File.Move(staged,dest);
                    return dest;
                }
                catch(IOException){if(!File.Exists(dest)&&!Directory.Exists(dest))throw;}
            }
            throw new IOException("目标目录同名项目过多");
        }

        private static readonly Dictionary<string,string> receipts28=new Dictionary<string,string>();
        private static readonly Queue<string> receiptOrder28=new Queue<string>();
                static readonly Dictionary<string,string> Incoming4=new Dictionary<string,string>();
        internal static string Sink4(HttpCtx c,Dictionary<string,object>b,long len){
            if(!DesktopAllowed(c)||c.Req.Header("X-QuickShare","")!="1")throw new IOException("仅本机可接收");
            string id=Read(b,"sink4"),step=Read(b,"step");
            if(!Regex.IsMatch(id,"^[a-f0-9]{32}$"))throw new IOException("无效任务");
            string dir=Read(b,"dst");
            if(dir==""){dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads","XunDrop");Directory.CreateDirectory(dir);}
            dir=LocalFolder(c,dir);
            string[] parts=Read(b,"name").Split('/');
            foreach(var part in parts){Check(part);if(part.Contains("\\")||part.Contains(":")||part=="."||part==".."||part.Any(char.IsControl))throw new IOException("无效名称");}
            foreach(var part in parts.Take(parts.Length-1)){
                string child=Path.Combine(dir,part);
                if(!Directory.Exists(child))Directory.CreateDirectory(child);
                if((File.GetAttributes(child)&FileAttributes.ReparsePoint)!=0)throw new IOException("不支持链接文件夹");
                dir=LocalFolder(c,child);
            }
            long pos=long.Parse(Read(b,"pos"));
            lock(Incoming4){
                string tmp;
                if(!Incoming4.TryGetValue(id,out tmp)){
                    if(pos!=0||step=="abort")throw new IOException("接收已停止");
                    tmp=Path.Combine(dir,".xundrop-"+Guid.NewGuid().ToString("N")+".part");
                    using(File.Open(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){}
                    Incoming4[id]=tmp;
                }
                if(Path.GetDirectoryName(tmp)!=dir||(File.GetAttributes(tmp)&FileAttributes.ReparsePoint)!=0)throw new IOException("路径已变更");
                try{
                    if(step=="abort"){File.Delete(tmp);Incoming4.Remove(id);return "{\"ok\":true}";}
                    using(var output=new FileStream(tmp,FileMode.Open,FileAccess.Write,FileShare.None)){
                        if(output.Length!=pos)throw new IOException("分片不连续");
                        output.Position=pos;
                        var buf=new byte[65536];
                        while(len>0){int n=c.Req.BodyStream.Read(buf,0,(int)Math.Min(len,buf.Length));if(n<=0)throw new IOException("分片不完整");output.Write(buf,0,n);len-=n;pos+=n;}
                        output.Flush();
                    }
                    if(step=="finish"){
                        Incoming4.Remove(id);
                        return Receipt28(PublishLocal(tmp,dir,parts.Last(),false),pos,1);
                    }
                    return "{\"ok\":true}";
                }catch{Incoming4.Remove(id);if(File.Exists(tmp))File.Delete(tmp);throw;}
            }
        }

        internal static string SaveAttachment28(HttpCtx c,string dst,string name,byte[] data){
            if(!DesktopAllowed(c))throw new ArgumentException("仅本机可保存");
            Check(name);
            string parent=LocalFolder(c,dst);
            string temp=Path.Combine(parent,".qs-"+Guid.NewGuid().ToString("N"));
            try {
                File.WriteAllBytes(temp,data);
                return Receipt28(PublishLocal(temp,parent,name,false),data.Length,1);
            }finally{if(File.Exists(temp))File.Delete(temp);}
        }
        private static string Receipt28(string path,long done,int count)
        {
            string id=Guid.NewGuid().ToString("N");
            lock(receipts28){
                receipts28[id]=path;
                receiptOrder28.Enqueue(id);
                while(receiptOrder28.Count>160)receipts28.Remove(receiptOrder28.Dequeue());
            }
            return "{\"ok\":true,\"saved\":"+Q(path)+",\"openId\":"+Q(id)+",\"done\":"+done+",\"count\":"+count+"}";
        }

        private static string OpenSaved28(HttpCtx c,Dictionary<string,object> b)
        {
            if(!DesktopAllowed(c))throw new IOException("仅主机可打开下载记录");
            string path;
            lock(receipts28)if(!receipts28.TryGetValue(Read(b,"openId"),out path))throw new IOException("下载记录已失效");
            bool file=File.Exists(path);
            if(!file&&!Directory.Exists(path))throw new IOException("下载项目已移动或删除");
            if(Read(b,"parent")=="yes")
                Process.Start(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe"),"/select,\""+path+"\"");
            else {
                if(file&&!Regex.IsMatch(Path.GetExtension(path),@"^\.(png|jpe?g|gif|bmp|webp|mp4|mkv|wav|mp3|flac|mov|txt|pdf)$",RegexOptions.IgnoreCase)
                    &&MessageBox.Show("确认来源可信后再打开此文件。\n"+path,"熙俊快传",MessageBoxButtons.OKCancel,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.OK)
                    return "{\"ok\":true}";
                Process.Start(new ProcessStartInfo(path){UseShellExecute=true});
            }
            return "{\"ok\":true}";
        }





        private static string SaveLocal(HttpCtx c, Dictionary<string,object> b)
        {
            if(!DesktopAllowed(c))throw new IOException("只有共享主机本机能使用本机保存窗口");
            List<object> paths=b.ContainsKey("paths")?b["paths"] as List<object>:null;
            if(paths==null||paths.Count==0||paths.Any(p=>!(p is string)))throw new IOException("请先选择文件夹");
            string[] rel=paths.Cast<string>().Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            string[] src=rel.Select(p=>Resolve(c.Cfg,p)).ToArray();
            if(src.Any(p=>!Directory.Exists(p)&&!File.Exists(p)))throw new IOException("源文件或目录不存在");
            foreach(string path in src)Demand(c,path,true);
            string id=Read(b,"tx");
            long done=0,total=0;
            int count=0,passed=0;
            var report=c.Cfg.Visitors.DesktopReporter(c,id);
            Action pulse=delegate{report(done,total,passed,count);};
            pulse();
            string stage=PrepareLocation(src,SelectedParent(c,b,src));
            string parent=Path.GetDirectoryName(stage);
            string saved="";
            try
            {
                pulse();
                foreach(string p in src)
                    Walk(p,"",delegate(string f,string n,bool dir){
                        Demand(c,f);
                        if(!dir){total+=new FileInfo(f).Length;count++;}
                        if(count%128==0)pulse();
                    });
                pulse();
                byte[] buffer=new byte[1024*1024];
                for(int i=0;i<src.Length;i++)
                {
                    string target=Path.Combine(stage,i.ToString());
                    Walk(src[i],"",delegate(string f,string n,bool dir){
                        pulse();
                        Demand(c,f);
                        string dest=n.Length==0?target:Path.Combine(target,n.Substring(1).Replace('/',Path.DirectorySeparatorChar));
                        if(dir){Directory.CreateDirectory(dest);return;}
                        using(FileStream input=File.OpenRead(f))
                        using(FileStream output=new FileStream(dest,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                            int length;
                            while((length=input.Read(buffer,0,buffer.Length))>0){
                                pulse();
                                output.Write(buffer,0,length);
                                done+=length;
                            }
                        }
                        File.SetLastWriteTimeUtc(dest,File.GetLastWriteTimeUtc(f));
                        passed++;
                    });
                }
                if(done!=total||passed!=count)throw new IOException("复制期间源目录有变化，请重试");
                pulse();
                for(int i=0;i<src.Length;i++){
                    string target=Path.Combine(stage,i.ToString());
                    saved=PublishLocal(target,parent,rel[i].Split('/').Last(),Directory.Exists(target));
                }
                return Receipt28(src.Length==1?saved:parent,done,passed);
            }
            finally
            {
                try{Directory.Delete(stage,true);}catch(IOException){}catch(UnauthorizedAccessException){}
            }
        }

        private sealed class RemoteWebClient30
        {
            private readonly Uri origin;
            private readonly string remotePassword;
            private readonly CookieContainer cookies = new CookieContainer();
            private bool warmed;

            public RemoteWebClient30(Uri origin)
            {
                this.origin = origin;
                this.remotePassword = RemoteWeb30.PasswordFor34(origin);

            }

            private HttpWebRequest Create(string path, string method, byte[] body)
            {
                Uri url = new Uri(origin, path);
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
                req.ServerCertificateValidationCallback=RemoteWeb30.PeerCertificate28(origin);
                req.Method = method;
                req.CookieContainer = cookies;
                req.Timeout = 20000;
                req.ReadWriteTimeout = 120000;
                req.AllowAutoRedirect = false;
                req.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
                req.UserAgent = "XunDrop-V3-RemoteDownload/3.0 (Windows NT 10.0; Win64; x64)";
                if (!String.IsNullOrEmpty(remotePassword))
                    req.Headers[HttpRequestHeader.Authorization] = "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes(":" + remotePassword));
                if (body != null)
                {
                    req.ContentType = "application/json; charset=utf-8";
                    req.Headers.Add("X-QuickShare", "1");
                    req.ContentLength = body.Length;
                    using (Stream s = req.GetRequestStream()) s.Write(body, 0, body.Length);
                }
                return req;
            }

            private void Warm()
            {
                if (warmed) return;
                warmed = true;
                try
                {
                    using (HttpWebResponse rs = (HttpWebResponse)Create("/files/", "GET", null).GetResponse())
                    using (Stream s = rs.GetResponseStream())
                    {
                        byte[] buffer = new byte[8192];
                        while (s.Read(buffer, 0, buffer.Length) > 0) { }
                    }
                }
                catch { }
            }

            public string Forward28(HttpCtx c,Dictionary<string,object> b,string rel,string op)
            {
                Warm();
                string meta="{\"src\":"+Q(rel)+",\"op\":"+Q(op)+",\"name\":"+Q(Read(b,"name"))+",\"id\":"+Q(Read(b,"id"));
                HttpWebRequest req=Create("/api/items","POST",null);
                req.AllowAutoRedirect=false;
                req.Headers["X-QuickShare"]="1";
                req.AllowWriteStreamBuffering=false;
                if(op=="chunk"){
                    long size=Convert.ToInt64(b["partSize"]);
                    if(size<0||size>4194304||c.Req.Header("X-QS-Part","")=="")throw new IOException("分片无效");
                    meta+=",\"last\":"+Q(Read(b,"last"))+",\"partSize\":"+size+",\"offset\":"+Convert.ToInt64(b["offset"])+"}";
                    req.Headers["X-QS-Part"]=Uri.EscapeDataString(meta);
                    req.ContentType="application/octet-stream";
                    req.ContentLength=size;
                    using(Stream output=req.GetRequestStream()){
                        byte[] buf=new byte[65536];
                        while(size>0){
                            int n=c.Req.BodyStream.Read(buf,0,(int)Math.Min(size,buf.Length));
                            if(n<=0)throw new IOException("上传中断");
                            output.Write(buf,0,n);
                            size-=n;
                        }
                    }
                }else{
                    byte[] data=Encoding.UTF8.GetBytes(meta+"}");
                    req.ContentType="application/json";
                    req.ContentLength=data.Length;
                    using(Stream stream=req.GetRequestStream())stream.Write(data,0,data.Length);
                }
                using(HttpWebResponse response=(HttpWebResponse)req.GetResponse())
                using(StreamReader reader=new StreamReader(response.GetResponseStream(),Encoding.UTF8)){
                    string json=reader.ReadToEnd();
                    if(response.StatusCode!=HttpStatusCode.OK||!json.StartsWith("{"))throw new IOException("对方未确认上传");
                    return json;
                }
            }
            public string Metadata(string op,string rel,string name){
                Warm();
                string payload="{\"op\":"+Q(op)+",\"src\":"+Q(rel)+",\"name\":"+Q(name??"")+"}";
                using(var response=Create("/api/items","POST",Encoding.UTF8.GetBytes(payload)).GetResponse())
                using(var reader=new StreamReader(response.GetResponseStream(),Encoding.UTF8)){
                    var json=reader.ReadToEnd();
                    object ok;
                    var result=op=="mkdir"?MiniJson.Parse(json) as Dictionary<string,object>:null;
                    if(result!=null&&result.TryGetValue("ok",out ok)&&true.Equals(ok))return "{\"ok\":true}";
                    return json;
                }
            }
            public string ListJson(string remoteRel)
            {
                Warm();
                string payload = "{\"op\":\"list\",\"src\":" + Q(remoteRel ?? "") + "}";
                byte[] body = Encoding.UTF8.GetBytes(payload);
                using (HttpWebResponse rs = (HttpWebResponse)Create("/api/items", "POST", body).GetResponse())
                using (Stream s = rs.GetResponseStream())
                using (MemoryStream ms = new MemoryStream())
                {
                    byte[] buffer = new byte[65536];
                    int n;
                    while ((n = s.Read(buffer, 0, buffer.Length)) > 0) ms.Write(buffer, 0, n);
                    return Encoding.UTF8.GetString(ms.ToArray());
                }
            }

            public void Download(string remoteRel, Stream output, Action<long> onBytes)
            {
                Warm();
                string escaped = string.Join("/", (remoteRel ?? "").Split('/').Select(Uri.EscapeDataString).ToArray());
                string path = "/files/" + escaped + "?download=1";
                using (HttpWebResponse rs = (HttpWebResponse)Create(path, "GET", null).GetResponse())
                using (Stream input = rs.GetResponseStream())
                {
                    byte[] buffer = new byte[262144];
                    int n;
                    while ((n = input.Read(buffer, 0, buffer.Length)) > 0)

                    {
                        output.Write(buffer, 0, n);
                        if (onBytes != null) onBytes(n);
                    }
                    if(rs.ContentLength>=0 && output.Length!=rs.ContentLength)throw new IOException("远端传输不完整，请重试");
                }
            }
        }

        private static string RemoteVirtualToRel30(string virtualPath, out Uri origin)
        {
            origin = null;
            string p = (virtualPath ?? "").Replace('\\', '/').Trim('/');
            string[] seg = p.Split('/');
            if (seg.Length < 3 || !seg[0].StartsWith("r30w-", StringComparison.Ordinal) || !seg[1].Equals("files", StringComparison.OrdinalIgnoreCase))
                throw new IOException("请选择对方共享里的具体文件夹");
            try { origin = RemoteWeb30.OriginFromToken34(seg[0]); }
            catch { throw new IOException("远程设备地址无效"); }
            if (origin.Scheme != "http" && origin.Scheme != "https") throw new IOException("远程协议无效");
            return string.Join("/", seg.Skip(2).ToArray());
        }

        private static string SafeRemoteRelative30(string rel)
        {
            string[] parts = (rel ?? "").Replace('\\', '/').Split('/');
            List<string> clean = new List<string>();
            foreach (string raw in parts)
            {
                string part = raw;
                if (part.Length == 0 || part == ".") continue;
                if (part == "..") throw new IOException("远程目录包含无效路径");
                Check(part);
                clean.Add(part);
            }
            return clean.Count == 0 ? "" : Path.Combine(clean.ToArray());
        }

        private static bool RemoteIsDirectory30(RemoteWebClient30 client, string rel)
        {
            try
            {
                string json = client.ListJson(rel);
                Dictionary<string, object> d = MiniJson.Parse(json) as Dictionary<string, object>;
                return d != null && d.ContainsKey("files");
            }
            catch { return false; }
        }

        private static void RemoteScan30(RemoteWebClient30 client, string dir, List<KeyValuePair<string, long>> files)
        {
            string json = client.ListJson(dir);
            Dictionary<string, object> d = MiniJson.Parse(json) as Dictionary<string, object>;
            if (d == null) throw new IOException("对方目录列表无法解析");
            if (d.ContainsKey("need")) throw new IOException("对方需要访问密码，请先在应用内打开该共享并完成验证");
            List<object> rows = d.ContainsKey("files") ? d["files"] as List<object> : null;
            if (rows == null) throw new IOException("对方目录不可读取");
            foreach (object rowObj in rows)
            {
                List<object> row = rowObj as List<object>;
                if (row == null || row.Count == 0 || row[0] == null) continue;
                string name = Convert.ToString(row[0], CultureInfo.InvariantCulture);
                if (String.IsNullOrEmpty(name)) continue; Check(name);
                string child = String.IsNullOrEmpty(dir) ? name : dir + "/" + name;
                bool isDir = row.Count > 1 && row[1] is bool && (bool)row[1];
                if (isDir) {files.Add(new KeyValuePair<string,long>(child,-1));RemoteScan30(client, child, files);}
                else
                {
                    long size = 0;
                    if (row.Count > 2 && row[2] != null)
                        long.TryParse(Convert.ToString(row[2], CultureInfo.InvariantCulture), NumberStyles.Integer, CultureInfo.InvariantCulture, out size);
                    files.Add(new KeyValuePair<string, long>(child, size));
                }
            }
        }

        private static string SaveRemoteWeb30(HttpCtx c, Dictionary<string, object> b)
        {
            if (!DesktopAllowed(c)) throw new IOException("只有共享主机本机能保存到电脑");
            List<object> paths = b.ContainsKey("paths") ? b["paths"] as List<object> : null;
            if (paths == null || paths.Count == 0 || paths.Any(p => !(p is string))) throw new IOException("请先选择要下载的文件夹");
            string[] virtualPaths = paths.Cast<string>().Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            Uri firstOrigin;
            RemoteVirtualToRel30(virtualPaths[0], out firstOrigin);
            foreach (string vp in virtualPaths)
            {
                Uri o;
                RemoteVirtualToRel30(vp, out o);
                if (!String.Equals(o.GetLeftPart(UriPartial.Authority), firstOrigin.GetLeftPart(UriPartial.Authority), StringComparison.OrdinalIgnoreCase))
                    throw new IOException("一次只能下载同一台设备上的文件");
            }

            string parent = LocalFolder(c, Read(b, "dst"));
            string newFolder = Read(b, "newFolder");
            if (newFolder != "")
            {
                Check(newFolder);
                parent = Path.Combine(parent, newFolder);
                if (Directory.Exists(parent) || File.Exists(parent)) throw new IOException("已有同名项目，请改名或选择其他位置");
                Directory.CreateDirectory(parent);
                parent = LocalFolder(c, parent);
            }

            string id = Read(b, "tx");
            long done = 0, total = 0;
            int count = 0, passed = 0;
            Action<long, long, int, int> report = c.Cfg.Visitors.DesktopReporter(c, id);
            Action pulse = delegate { report(done, total, passed, count); };
            string saved=parent;
            pulse();

            string stage = Path.Combine(parent, ".qs-" + Guid.NewGuid().ToString("N").Substring(0, 16));
            Directory.CreateDirectory(stage);
            RemoteWebClient30 client = new RemoteWebClient30(firstOrigin);
            try
            {
                List<KeyValuePair<string, long>>[] allFiles = new List<KeyValuePair<string, long>>[virtualPaths.Length];
                bool[] isDirs = new bool[virtualPaths.Length];
                for (int i = 0; i < virtualPaths.Length; i++)
                {
                    Uri origin;
                    string rel = RemoteVirtualToRel30(virtualPaths[i], out origin);
                    isDirs[i] = RemoteIsDirectory30(client, rel);
                    allFiles[i] = new List<KeyValuePair<string, long>>();
                    if (isDirs[i]) RemoteScan30(client, rel, allFiles[i]);
                    else allFiles[i].Add(new KeyValuePair<string, long>(rel, 0));
                    foreach (KeyValuePair<string, long> f in allFiles[i]) if(f.Value>=0){ total += f.Value; count++; }
                    pulse();
                }

                for (int i = 0; i < virtualPaths.Length; i++)
                {
                    Uri origin;
                    string sourceRel = RemoteVirtualToRel30(virtualPaths[i], out origin);
                    string root = Path.Combine(stage, i.ToString());
                    if(isDirs[i])Directory.CreateDirectory(root);
                    foreach (KeyValuePair<string, long> item in allFiles[i])
                    {
                        string relative;
                        if (isDirs[i])
                        {
                            if (!item.Key.StartsWith(sourceRel + "/", StringComparison.OrdinalIgnoreCase)) continue;
                            relative = item.Key.Substring(sourceRel.Length + 1);
                        }
                        else relative = sourceRel.Split('/').Last();

                        string dest = isDirs[i]?Path.Combine(root, SafeRemoteRelative30(relative)):root;
                        if(item.Value<0){Directory.CreateDirectory(dest);continue;}
                        string destDir = Path.GetDirectoryName(dest);
                        if (!String.IsNullOrEmpty(destDir)) Directory.CreateDirectory(destDir);
                        pulse();
                        using (FileStream output = new FileStream(dest, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                        {
                            client.Download(item.Key, output, delegate(long n)
                            {
                                done += n;
                                pulse();
                            });
                        }
                        passed++;
                        pulse();
                    }
                    string name = sourceRel.Split('/').Last();
                    saved=PublishLocal(root,parent,name,isDirs[i]);
                }
                pulse();
                return Receipt28(virtualPaths.Length==1?saved:parent,done,passed);
            }
            finally
            {
                try { Directory.Delete(stage, true); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }

		public static string Archive(HttpCtx ctx, List<object> paths)
		{
			if (paths == null || paths.Count == 0)
			{
				throw new IOException("请选择文件");
			}
			FileStream fileStream = new FileStream(Path.Combine(Path.GetTempPath(), string.Concat(Guid.NewGuid(), ".zip")), FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, 65536, FileOptions.DeleteOnClose);
			try
			{
				ZipArchive z = new ZipArchive(fileStream, ZipArchiveMode.Create, true, Encoding.UTF8);
				try
				{
					foreach (string path in paths)
					{
						string text2 = Resolve(ctx.Cfg, path);
						Demand(ctx, text2, true);
						Walk(text2, path.Split('/').Last(), delegate(string f, string n, bool d)
						{
							Demand(ctx, f);
							ZipArchiveEntry zipArchiveEntry = z.CreateEntry(n + (d ? "/" : ""), CompressionLevel.NoCompression);
							if (!d)
							{
								using (FileStream fileStream2 = File.OpenRead(f))
								{
									using (Stream destination = zipArchiveEntry.Open())
									{
										fileStream2.CopyTo(destination);
									}
								}
							}
						});
					}
				}
				finally
				{
					if (z != null)
					{
						((IDisposable)z).Dispose();
					}
				}
				fileStream.Position = 0L;
				ctx.Resp.Stream = fileStream;
				ctx.Resp.StreamCount = fileStream.Length;
				ctx.Resp.Headers.Add(new KeyValuePair<string, string>("Content-Type", "application/zip"));
				ctx.Resp.Headers.Add(new KeyValuePair<string, string>("Content-Disposition", "attachment; filename=QuickShare.zip"));
				return null;
			}
			catch
			{
				fileStream.Dispose();
				throw;
			}
		}

		private static string RemoteWebAuth34(HttpCtx c, Dictionary<string, object> b)
		{
			if (!DesktopAllowed(c)) throw new IOException("只有本机桌面端可以保存远程访问密码");
			string key = Read(b, "key");
			string password = Read(b, "password");
			Uri origin = RemoteWeb30.OriginFromToken34(key);
			RemoteWeb30.VerifyPassword34(origin, password);
			return "{\"ok\":true}";
		}

		public static string Run(HttpCtx ctx, Dictionary<string, object> b)
		{
			string text = Read(b, "op");
			bool desktopControlWhileStopped33 = !ctx.Cfg.Running && VisitorGate.Admin(ctx);
			if ((!ctx.Cfg.Running && !desktopControlWhileStopped33) || ctx.Req.Method != "POST" || ctx.Req.Header("X-QuickShare", "") != "1")
			{
				throw new IOException("请刷新共享页面");
			}
			string text2 = Read(b, "src");
			string text3 = Read(b, "dst");
            if(text2.StartsWith("r30w-",StringComparison.Ordinal)&&new[]{"info","media","mkdir","word","list","dirs"}.Contains(text)){
                if(!DesktopAllowed(ctx))throw new IOException("仅本机可使用远程浏览");
                Uri remote;
                string rel=RemoteVirtualToRel30(text2,out remote);
                return new RemoteWebClient30(remote).Metadata(text,rel,Read(b,"name"));
            }
            if((text=="chunk"||text=="uploadDir"||text=="cancelChunk")&&text2.StartsWith("r30w-",StringComparison.Ordinal))
            {
                if(!DesktopAllowed(ctx))throw new IOException("仅桌面端可以上传到共享设备");
                Uri origin;
                string rel=RemoteVirtualToRel30(text2,out origin);
                if(!Lan.OnLink(origin.Host)||origin.UserInfo!="")throw new IOException("请选择局域网设备");
                return new RemoteWebClient30(origin).Forward28(ctx,b,rel,text);
            }
			if(text=="enter"&&text2.StartsWith("r30w-",StringComparison.Ordinal))return "{\"ok\":true}";
			switch (text)
			{
			case "policy":
			case "setPolicy":
			case "account":
			case "verify":
			case "logout":
			case "release":
			case "session":
				return AccessApi(ctx, b);
			case "nav":
			case "rights":
				return Navigation(ctx, b);
			case "issue":
				return Issue(ctx, b);
			case "cancelChunk":
				return CancelChunk(ctx, b);
			case "chunk":
				return Chunk(ctx, b);
			case "look":
				return Appearance.Run(ctx, b, false);
			case "undo":
				return Undo(ctx, Read(b, "token"));
			case "saveFolders": return FolderList(ctx,b);
			            case "storage8":{
                if(!DesktopAllowed(ctx))throw new IOException("仅本机可用");
                if(Read(b,"set")=="yes"){
                    string path8=Read(b,"path");
                    ctx.Cfg.SaveFolder8=path8==""?"":LocalFolder(ctx,path8);
                    ctx.Cfg.Save();
                }
                return "{\"ok\":true,\"path\":"+Q(ctx.Cfg.SaveFolder8)+"}";
            }
            case "pickLocalFolder": return PickLocalFolder(ctx);
			case "hostState": return HostState276(ctx);
			case "pickShare": return PickShareFolder276(ctx);
			case "addShare": return AddShare276(ctx,b);
			case "removeShare": return RemoveShare276(ctx,b);
			case "openShare": return OpenShare276(ctx,b);
			case "hostOptions": return HostOptions276(ctx,b);
			case "hostProtocol": return HostProtocol30(ctx,b);
			case "hostDetect": return HostDetect30(ctx);
			case "hostOpenUrl": return HostOpenUrl30(ctx,b);
			case "hostRefreshPeers": return HostRefreshPeers30(ctx);
			case "hostConnect": return HostConnect30(ctx,b);
			case "hostPeerAction": return HostPeerAction30(ctx,b);
			case "hostUnmount": return HostUnmount30(ctx);
			case "hostOpenDisk": return HostOpenDisk30(ctx);
			case "attachRemoteRoot": return AttachRemoteRoot30(ctx,b);
			case "detachRemoteRoot": return DetachRemoteRoot30(ctx,b);
			case "quitApp": return QuitApp30(ctx);
			case "openNative": return OpenNative30(ctx);
            case "openSaved28": return OpenSaved28(ctx,b);
			case "saveLocal": return SaveLocal(ctx,b);
			case "saveRemoteWeb30": return SaveRemoteWeb30(ctx,b);
			case "remoteWebAuth34": return RemoteWebAuth34(ctx,b);
			case "zip":
				return Archive(ctx, b["paths"] as List<object>);
			case "roots":
				return "{\"ok\":true,\"names\":[" + string.Join(",", Dav.RootMap(ctx.Cfg).Keys.Select(Q).ToArray()) + "]}";
			case "search":
				return Search30(ctx, b, text2);
			default:
			{
				string text4 = Resolve(ctx.Cfg, text2);
				bool flag = text == "move" || text == "rename" || text == "delete";
				Demand(ctx, text4, flag || text == "copy" || text == "info", flag);
				switch (text)
				{
				case "reveal":
					Lan.Reveal(ctx, text4);
					return "{\"ok\":true}";
				case "enter":
					return EnterFolder(ctx, b, text4, text2);
				case "check":
					return "{\"ok\":true}";
				case "list":
					return Media8.Listing(ctx.Cfg, text2);
				case "uploadDir":
				{
					string[] array = Read(b, "name").Split('/');
					foreach (string text11 in array)
					{
						Check(text11);
						text4 = Path.Combine(text4, text11);
					}
					Demand(ctx, text4);
					if (!Can(ctx.Cfg, text4, 1))
					{
						throw new IOException("此目录不允许上传");
					}
					if (!Directory.Exists(text4))
					{
						Directory.CreateDirectory(text4);
						ctx.Cfg.Visitors.Change(ctx, "新建上传目录", text4);
					}
					return "{\"ok\":true}";
				}
				case "mkdir":
				{
					if (!ctx.Cfg.AllowWrite)
					{
						throw new IOException("共享目录只读");
					}
					string text8 = Read(b, "name");
					Check(text8);
					string text9 = Path.Combine(text4, text8);
					Demand(ctx, text9);
					if (Directory.Exists(text9) || File.Exists(text9))
					{
						throw new IOException("已存在同名项目");
					}
					if (!Can(ctx.Cfg, text9, 1))
					{
						throw new IOException("没有新建权限");
					}
					Directory.CreateDirectory(text9);
					if (!Directory.Exists(text9))
					{
						throw new IOException("创建失败");
					}
					ctx.Cfg.Visitors.Change(ctx, "新建文件夹", text9);
					return Remember(ctx, text, text2, text2 + "/" + text8, text9, text4);
				}
				case "word":
				{
					string text10 = Path.GetExtension(text4).ToLowerInvariant();
					if (text10 != ".docx" && text10 != ".docm" && text10 != ".dotx")
					{
						throw new IOException("仅支持新版 Word 格式");
					}
					StringBuilder stringBuilder = new StringBuilder();
					using (FileStream stream = File.OpenRead(text4))
					{
						using (ZipArchive zipArchive = new ZipArchive(stream, ZipArchiveMode.Read))
						{
							ZipArchiveEntry entry = zipArchive.GetEntry("word/document.xml");
							if (entry == null || entry.Length > 33554432)
							{
								throw new IOException("文档内容过大或已加密，请下载查阅");
							}
							using (Stream input = entry.Open())
							{
								using (XmlReader xmlReader = XmlReader.Create(input, new XmlReaderSettings
								{
									DtdProcessing = DtdProcessing.Prohibit,
									XmlResolver = null,
									MaxCharactersInDocument = 33554432L
								}))
								{
									bool flag3 = false;
									while (stringBuilder.Length < 300000 && xmlReader.Read())
									{
										if (xmlReader.NodeType == XmlNodeType.Element)
										{
											if (xmlReader.LocalName == "t")
											{
												flag3 = !xmlReader.IsEmptyElement;
											}
											if (xmlReader.LocalName == "br")
											{
												stringBuilder.AppendLine();
											}
											if (xmlReader.LocalName == "tab")
											{
												stringBuilder.Append("    ");
											}
										}
										else if (xmlReader.NodeType == XmlNodeType.EndElement)
										{
											if (xmlReader.LocalName == "t")
											{
												flag3 = false;
											}
											if (xmlReader.LocalName == "p")
											{
												stringBuilder.AppendLine();
											}
										}
										else if (flag3 && xmlReader.NodeType == XmlNodeType.Text)
										{
											stringBuilder.Append(xmlReader.Value, 0, Math.Min(xmlReader.Value.Length, 300000 - stringBuilder.Length));
										}
									}
								}
							}
						}
					}
					if (stringBuilder.Length >= 300000)
					{
						stringBuilder.AppendLine("… 预览已截断");
					}
					return "{\"ok\":true,\"text\":" + Q(stringBuilder.ToString()) + "}";
				}
				case "info":
					return Info(text4, text2);
				case "media":
					return MediaProperties.Read(text4);
				case "dirs":
					if (!Directory.Exists(text4))
					{
						throw new IOException("目录不存在");
					}
					return "{\"ok\":true,\"dirs\":[" + string.Join(",", (from d in Directory.GetDirectories(text4)
						where !RecycleFolder(d) && (File.GetAttributes(d) & FileAttributes.ReparsePoint) == 0
						select Q(Path.GetFileName(d))).ToArray()) + "]}";
				default:
				{
					if (!ctx.Cfg.AllowWrite || !text2.Contains("/"))
					{
						throw new IOException("共享入口或只读目录不能修改");
					}
					bool flag2 = Directory.Exists(text4);
					if (text != "copy" && !Can(ctx.Cfg, text4, (text == "delete") ? 2 : 3))
					{
						throw new IOException("目录权限不足");
					}
					if (text == "delete")
					{
						if (!flag2 && !File.Exists(text4))
						{
							throw new IOException("项目不存在");
						}
						HostDelete.Remove(text4, flag2, Read(b, "deleteMode"));
						ctx.Cfg.Visitors.Deleted(ctx, text4, flag2, Read(b, "deleteMode") == "permanent");
						return "{\"ok\":true}";
					}
					string path = ((text == "rename") ? Path.GetDirectoryName(text4) : Resolve(ctx.Cfg, text3));
					string text5 = ((text == "rename") ? Read(b, "name") : Path.GetFileName(text4));
					Check(text5);
					string target = Path.Combine(path, text5);
					Demand(ctx, target);
					if (!Can(ctx.Cfg, target, 1))
					{
						throw new IOException("目标目录不允许写入");
					}
					if (flag2 && target.StartsWith(text4 + "\\", StringComparison.OrdinalIgnoreCase))
					{
						throw new IOException("不能放进自己的子目录");
					}
					if (text == "copy" && target.Equals(text4, StringComparison.OrdinalIgnoreCase))
					{
						string text6 = (flag2 ? "" : Path.GetExtension(text5));
						string text7 = text5.Substring(0, text5.Length - text6.Length);
						int num = 1;
						do
						{
							target = Path.Combine(path, text7 + " - 副本" + ((num == 1) ? "" : (" (" + num + ")")) + text6);
							num++;
						}
						while (File.Exists(target) || Directory.Exists(target));
					}
					Demand(ctx, target, true, true);
					if (File.Exists(target) || Directory.Exists(target))
					{
						throw new IOException("目标已有同名项目，未覆盖");
					}
					switch (text)
					{
					case "copy":
						Walk(text4, "", delegate(string f, string n, bool d)
						{
							Demand(ctx, f);
							string text12 = ((n == "") ? target : Path.Combine(target, n.TrimStart('/')));
							if (d)
							{
								Directory.CreateDirectory(text12);
							}
							else
							{
								File.Copy(f, text12, false);
							}
						});
						break;
					case "move":
					case "rename":
						if (flag2)
						{
							Directory.Move(text4, target);
						}
						else
						{
							File.Move(text4, target);
						}
						break;
					default:
						throw new IOException("未知操作");
					}
					string current = ((text == "rename") ? text2.Substring(0, text2.LastIndexOf('/')) : text3) + "/" + Path.GetFileName(target);
					ctx.Cfg.Visitors.Change(ctx, (text == "rename") ? "重命名" : ((text == "move") ? "移动" : "复制"), text4, target);
					return Remember(ctx, text, text2, current, target, text4);
				}
				}
			}
			}
		}

		[DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
		private static extern SafeFileHandle CreateFile(string path, uint access, uint share, IntPtr sec, uint mode, uint flags, IntPtr template);

		[DllImport("kernel32.dll")]
		private static extern bool GetFileInformationByHandle(SafeFileHandle h, [Out] uint[] info);

		private static string Identity(string path)
		{
			using (SafeFileHandle safeFileHandle = CreateFile(path, 0u, 7u, IntPtr.Zero, 3u, 35651584u, IntPtr.Zero))
			{
				uint[] array = new uint[13];
				if (safeFileHandle.IsInvalid || !GetFileInformationByHandle(safeFileHandle, array))
				{
					throw new IOException("无法验证文件身份");
				}
				return array[7] + "-" + array[11] + "-" + array[12] + "-" + array[1] + "-" + array[2];
			}
		}

		private static Dictionary<string, string> SnapshotCopy(string path)
		{
			Dictionary<string, string> result = new Dictionary<string, string>();
			Walk(path, "", delegate(string f, string n, bool dir)
			{
				if (result.Count >= 10000)
				{
					throw new IOException("副本过大，无法撤销");
				}
				result[f] = Identity(f) + (dir ? "" : (":" + File.GetLastWriteTimeUtc(f).Ticks + ":" + new FileInfo(f).Length));
			});
			return result;
		}

		private static string Remember(HttpCtx ctx, string op, string rel, string current, string physical, string before)
		{
			try
			{
				Record record = new Record();
				record.Op = op;
				record.Original = rel;
				record.Current = current;
				record.Physical = physical;
				record.Before = before;
				record.Id = Identity(physical);
				record.Ip = ctx.Req.RemoteIp;
				Record record2 = record;
				if (op == "copy")
				{
					record2.Copies = SnapshotCopy(physical);
				}
				string text = Guid.NewGuid().ToString("N");
				lock (journal)
				{
					if (journal.Count >= 256)
					{
						journal.Remove(journal.OrderBy((KeyValuePair<string, Record> v) => v.Value.Time).First().Key);
					}
					journal[text] = record2;
				}
				return "{\"ok\":true,\"undo\":" + Q(text) + "}";
			}
			catch
			{
				return "{\"ok\":true}";
			}
		}

		private static string Undo(HttpCtx ctx, string key)
		{
			if (!ctx.Cfg.AllowWrite)
			{
				throw new IOException("共享目录只读");
			}
			lock (journal)
			{
				Record r;
				if (!journal.TryGetValue(key, out r) || r.Ip != ctx.Req.RemoteIp)
				{
					return "{\"ok\":false,\"expired\":true,\"error\":\"撤销记录已失效\"}";
				}
				string text = Resolve(ctx.Cfg, r.Current);
				Demand(ctx, text, true, true);
				if (!Can(ctx.Cfg, text, 2))
				{
					throw new IOException("目录不允许撤销");
				}
				if (text != r.Physical || Identity(text) != r.Id)
				{
					throw new IOException("项目已被替换，无法撤销");
				}
				if (r.Op == "mkdir")
				{
					Directory.Delete(text, false);
				}
				else if (r.Op == "copy")
				{
					Dictionary<string, string> dictionary = SnapshotCopy(text);
					if (dictionary.Count != r.Copies.Count || dictionary.Any((KeyValuePair<string, string> p) => !r.Copies.ContainsKey(p.Key) || r.Copies[p.Key] != p.Value))
					{
						throw new IOException("副本已修改，已保留");
					}
					foreach (string item in dictionary.Keys.OrderByDescending((string k) => k.Length))
					{
						if (Directory.Exists(item))
						{
							Directory.Delete(item, false);
						}
						else
						{
							File.Delete(item);
						}
					}
				}
				else
				{
					int num = r.Original.LastIndexOf('/');
					string text2 = Path.Combine(Resolve(ctx.Cfg, r.Original.Substring(0, num)), r.Original.Substring(num + 1));
					Demand(ctx, text2, true, true);
					if (!Can(ctx.Cfg, text2, 1))
					{
						throw new IOException("不能写入原目录");
					}
					if (text2 != r.Before || File.Exists(text2) || Directory.Exists(text2))
					{
						throw new IOException("原位置已变化或存在同名项目，未覆盖");
					}
					if (Directory.Exists(text))
					{
						Directory.Move(text, text2);
					}
					else
					{
						File.Move(text, text2);
					}
				}
				ctx.Cfg.Visitors.Change(ctx, "撤销" + ((r.Op == "mkdir") ? "新建文件夹" : ((r.Op == "copy") ? "复制" : ((r.Op == "rename") ? "重命名" : "移动"))), text, (r.Op == "move" || r.Op == "rename") ? r.Before : null);
				journal.Remove(key);
				return "{\"ok\":true}";
			}
		}

		private static void LoadRules()
		{
			if (rules == null)
			{
				rules = (File.Exists(RulesFile) ? ((Dictionary<string, object>)MiniJson.Parse(File.ReadAllText(RulesFile))) : new Dictionary<string, object>());
			}
			if (rules == null)
			{
				throw new IOException();
			}
		}

		private static string Key(string p)
		{
			return Path.GetFullPath(p).TrimEnd('\\').ToUpperInvariant();
		}

		internal static bool Can(Config cfg, string p, int mask)
		{
			if (!cfg.AllowWrite || string.IsNullOrEmpty(p))
			{
				return false;
			}
			try
			{
				lock (ruleLock)
				{
					LoadRules();
					string text = Key(p);
					bool result = false;
					foreach (string value2 in Dav.RootMap(cfg).Values)
					{
						string text2 = Key(value2);
						bool flag = text == text2 || text.StartsWith(text2 + "\\");
						if (flag || text2.StartsWith(text + "\\"))
						{
							if (flag)
							{
								result = true;
							}
							object value;
							if (rules.TryGetValue(text2, out value) && (Convert.ToInt32(value) & mask) != mask)
							{
								return false;
							}
						}
					}
					string text3 = text;
					while (!string.IsNullOrEmpty(text3) && !text3.EndsWith(":"))
					{
						if (File.Exists(text3) || Directory.Exists(text3))
						{
							Plain(text3);
						}
						text3 = Path.GetDirectoryName(text3);
					}
					return result;
				}
			}
			catch
			{
				return false;
			}
		}

		private static string Navigation(HttpCtx c, Dictionary<string, object> b)
		{
			Dictionary<string, string> dictionary = Dav.RootMap(c.Cfg);
			if(!c.Cfg.Running)
			{
				List<string> stoppedLocalRoots=dictionary.Keys
					.Where(k=>!k.StartsWith("r30-",StringComparison.OrdinalIgnoreCase)
						&&!k.StartsWith("r30w-",StringComparison.OrdinalIgnoreCase))
					.ToList();
				foreach(string stoppedKey in stoppedLocalRoots)dictionary.Remove(stoppedKey);
			}
			bool flag = VisitorGate.Admin(c);
			lock (ruleLock)
			{
				LoadRules();
				if (Read(b, "op") == "rights")
				{
					string value;
					int result;
					if (!flag || !dictionary.TryGetValue(Read(b, "src"), out value) || !int.TryParse(Read(b, "mode"), out result) || result < 0 || result > 3)
					{
						throw new IOException("无权修改");
					}
					Dictionary<string, object> dictionary2 = new Dictionary<string, object>(rules);
					dictionary2[Key(value)] = result;
					Directory.CreateDirectory(Path.GetDirectoryName(RulesFile));
					File.WriteAllText(RulesFile + ".tmp", "{" + string.Join(",", dictionary2.Select((KeyValuePair<string, object> x) => Q(x.Key) + ":" + Convert.ToInt32(x.Value)).ToArray()) + "}");
					if (File.Exists(RulesFile))
					{
						File.Replace(RulesFile + ".tmp", RulesFile, null);
					}
					else
					{
						File.Move(RulesFile + ".tmp", RulesFile);
					}
					object value2;
					int num = (rules.TryGetValue(Key(value), out value2) ? Convert.ToInt32(value2) : 3);
					rules = dictionary2;
					string[] array = new string[4] { "只读", "可上传", "可删除", "可读写" };
					if (num != result)
					{
						c.Cfg.Visitors.Change(c, "目录权限 " + array[num] + " → " + array[result], value);
					}
				}
				return "{\"ok\":true,\"desktop\":"+(DesktopAllowed(c)?"true":"false")+",\"admin\":" + (flag ? "true" : "false") + ",\"write\":" + (c.Cfg.AllowWrite ? "true" : "false") + ",\"roots\":[" + string.Join(",", dictionary.Select((KeyValuePair<string, string> x) => "[" + Q(x.Key) + "," + Q(Path.GetPathRoot(x.Value).StartsWith("\\\\") ? "网络" : Path.GetPathRoot(x.Value).TrimEnd('\\')) + "," + (rules.ContainsKey(Key(x.Value)) ? Convert.ToInt32(rules[Key(x.Value)]) : 3) + "]").ToArray()) + "]}";
			}
		}

		private static string Issue(HttpCtx c, Dictionary<string, object> b)
		{
			List<object> list = b["paths"] as List<object>;
			string text = Read(b, "code");
			int result;
			int result2;
			if (list == null || list.Count < 1 || list.Count > 200 || !int.TryParse(Read(b, "minutes"), out result) || result < 1 || result > 43200 || !int.TryParse(Read(b, "count"), out result2) || result2 < 1 || result2 > 9999 || !Regex.IsMatch(text, "\\A(?:[a-zA-Z0-9]{4,16})?\\z"))
			{
				throw new IOException("请检查有效期、下载次数及提取码");
			}
			Ticket ticket = new Ticket();
			ticket.Paths = list;
			ticket.Code = text;
			ticket.Left = result2;
			ticket.End = DateTime.UtcNow.AddMinutes(result);
			ticket.Originals = list.Select((object x) => Resolve(c.Cfg, (string)x)).ToArray();
			Ticket ticket2 = ticket;
			string[] originals = ticket2.Originals;
			foreach (string path in originals)
			{
				Demand(c, path, true);
			}
			string text2 = Guid.NewGuid().ToString("N");
			lock (tickets)
			{
				string[] array = (from x in tickets
					where x.Value.End <= DateTime.UtcNow || x.Value.Left <= 0
					select x.Key).ToArray();
				foreach (string key in array)
				{
					tickets.Remove(key);
				}
				if (tickets.Count >= 500)
				{
					throw new IOException("临时链接过多");
				}
				tickets[text2] = ticket2;
			}
			return "{\"ok\":true,\"id\":" + Q(text2) + "}";
		}

		internal static void Redeem(HttpCtx c)
		{
			string key = c.Req.Path.Substring(3);
			c.Resp.Headers.Add(new KeyValuePair<string, string>("Cache-Control", "no-store"));
			try
			{
				Ticket value;
				lock (tickets)
				{
					if (!tickets.TryGetValue(key, out value))
					{
						throw new IOException();
					}
				}
				lock (value)
				{
					if (value.Left <= 0 || value.End <= DateTime.UtcNow)
					{
						throw new IOException();
					}
					foreach (object path in value.Paths)
					{
						Demand(c, Resolve(c.Cfg, (string)path), true);
					}
					if (c.Req.Method == "GET")
					{
						TicketPost(c);
						c.Resp.Headers.Add(new KeyValuePair<string, string>("Content-Type", "text/html; charset=utf-8"));
						c.Resp.Body = Encoding.UTF8.GetBytes("<meta name=viewport content='width=device-width,initial-scale=1'><title>熙俊快传</title><style>body{background:#101829;color:white;font:16px system-ui}form{margin:14vh auto;padding:28px;border-radius:20px;background:#1b263c;max-width:360px}input,button{padding:12px;border:0;border-radius:9px;width:100%;margin:8px 0}button{background:#4675f6;color:white}</style><form method=post><h2>熙俊快传 · 临时分享</h2>" + value.Paths.Count + " 项 · 剩余 " + value.Left + " 次<p>有效至 " + value.End.ToLocalTime().ToString("yyyy-MM-dd HH:mm") + "（主机时间）</p>" + ((value.Code == "") ? "" : "<input required name=code placeholder=请输入提取码 maxlength=16>") + "<button>下载 ZIP</button></form>");
						return;
					}
					if (c.Req.Method != "POST" || c.Req.BodyLen < 0 || c.Req.BodyLen > 100)
					{
						throw new IOException();
					}
					if (value.Code != "")
					{
						byte[] bytes = new BinaryReader(c.Req.BodyStream).ReadBytes((int)c.Req.BodyLen);
						if (Encoding.ASCII.GetString(bytes) != "code=" + value.Code)
						{
							throw new IOException();
						}
					}
					if (!value.Originals.SequenceEqual(value.Paths.Select((object x) => Resolve(c.Cfg, (string)x))))
					{
						throw new IOException();
					}
					Archive(c, value.Paths);
					value.Left--;
				}
			}
			catch (Challenge)
			{
				throw;
			}
			catch
			{
				c.Cfg.Visitors.Reject(c, 403, "提取码错误、文件不可用或链接已失效");
			}
		}

		internal static string Live(string ip)
		{
			List<string> list = new List<string>();
			lock (parts)
			{
				foreach (Part value in parts.Values)
				{
					if (!(value.Ip != ip) && value.Label != null && !((DateTime.UtcNow - value.Used).TotalSeconds > 5.0))
					{
						long num = ((value.Rate > 0) ? value.Rate : ((long)((double)value.Bytes / Math.Max(0.2, (DateTime.UtcNow - value.Start).TotalSeconds))));
						list.Add("{\"path\":" + Q(value.Label) + ",\"speed\":" + num + "}");
					}
				}
			}
			return "[" + string.Join(",", list.ToArray()) + "]";
		}

		private static string CancelChunk(HttpCtx c, Dictionary<string, object> b)
		{
			string key = Read(b, "id");
			Part value;
			lock (parts)
			{
				if (!parts.TryGetValue(key, out value) || value.Ip != c.Req.RemoteIp)
				{
					throw new IOException("任务已失效");
				}
			}
			lock (value)
			{
				File.Delete(value.Path);
				lock (parts)
				{
					parts.Remove(key);
				}
			}
			return "{\"ok\":true}";
		}

		private static string Chunk(HttpCtx c, Dictionary<string, object> b)
		{
			string id = Read(b, "tx");
			string name = Read(b, "name");
			string text = c.Cfg.Visitors.UploadState(c, id, name, 0L, false);
			if (text != "run")
			{
				return "{\"ok\":true,\"state\":" + Q(text) + "}";
			}
			GC.KeepAlive(cleanup);
			string text2 = Resolve(c.Cfg, Read(b, "src"));
			string[] array = Read(b, "name").Split('/');
			string[] array2 = array;
			foreach (string text3 in array2)
			{
				Check(text3);
				text2 = Path.Combine(text2, text3);
			}
			Demand(c, text2);
			if (!Can(c.Cfg, text2, 1))
			{
				throw new IOException("目标目录没有上传权限");
			}
			if (File.Exists(text2) || Directory.Exists(text2))
			{
				throw new IOException("目标已有同名项目，请更名或换一个文件夹");
			}
			bool flag = c.Req.Header("X-QS-Part", "") != "";
			byte[] array3 = (flag ? null : Convert.FromBase64String(Read(b, "data")));
			if (!flag && array3.Length > 524288)
			{
				throw new IOException();
			}
			string text4 = Read(b, "id");
			Part value;
			lock (parts)
			{
				if (text4 == "")
				{
					if (parts.Count >= 200)
					{
						throw new IOException("上传队列已满");
					}
					text4 = Guid.NewGuid().ToString("N");
					Part part = new Part();
					part.Ip = c.Req.RemoteIp;
					part.Path = Path.GetTempFileName();
					part.Dest = text2;
					part.Label = Read(b, "src") + "/" + Read(b, "name");
					value = part;
					parts[text4] = value;
				}
				else if (!parts.TryGetValue(text4, out value) || value.Ip != c.Req.RemoteIp || value.Dest != text2)
				{
					throw new IOException("上传已过期");
				}
				value.Used = DateTime.UtcNow;
			}
			lock (value)
			{
				using (FileStream fileStream = new FileStream(value.Path, FileMode.Open, FileAccess.Write))
				{
					if (fileStream.Length != Convert.ToInt64(b["offset"]))
					{
						throw new IOException("分片位置不匹配");
					}
					fileStream.Position = fileStream.Length;
					if (flag)
					{
						byte[] array4 = new byte[65536];
						long num = ((c.Req.BodyLen < 0) ? Convert.ToInt64(b["partSize"]) : c.Req.BodyLen);
						while (num > 0)
						{
							int num2 = c.Req.BodyStream.Read(array4, 0, (int)Math.Min(array4.Length, num));
							if (num2 <= 0)
							{
								throw new IOException("传输中断");
							}
							fileStream.Write(array4, 0, num2);
							num -= num2;
							lock (parts)
							{
								value.Received(num2);
							}
						}
						if (c.Req.BodyLen < 0 && c.Req.BodyStream.ReadByte() != -1)
						{
							throw new IOException("分片超过声明长度");
						}
					}
					else
					{
						fileStream.Write(array3, 0, array3.Length);
						lock (parts)
						{
							value.Received(array3.Length);
						}
					}
				}
				if (c.Cfg.Visitors.UploadState(c, id, name, 0L, false) == "cancel")
				{
					File.Delete(value.Path);
					lock (parts)
					{
						parts.Remove(text4);
					}
					return "{\"ok\":true,\"state\":\"cancel\"}";
				}
				if (Read(b, "last") == "yes")
				{
					Demand(c, text2);
					long length = new FileInfo(value.Path).Length;
					Directory.CreateDirectory(Path.GetDirectoryName(text2));
					if (string.Equals(Path.GetPathRoot(value.Path), Path.GetPathRoot(text2), StringComparison.OrdinalIgnoreCase))
					{
						File.Move(value.Path, text2);
					}
					else
					{
						File.Copy(value.Path, text2, false);
					}
					c.Cfg.Visitors.UploadState(c, id, name, length, true);
					File.Delete(value.Path);
					lock (parts)
					{
						parts.Remove(text4);
					}
				}
			}
			return "{\"ok\":true,\"id\":" + Q(text4) + "}";
		}

		private static void LoadAccess()
		{
			if (locks != null)
			{
				return;
			}
			Dictionary<string, string> dictionary = new Dictionary<string, string>();
			Dictionary<string, Rule> dictionary2 = new Dictionary<string, Rule>();
			try
			{
				using (BinaryReader binaryReader = new BinaryReader(File.OpenRead(Store)))
				{
					if (binaryReader.ReadString() != "QS1")
					{
						throw new InvalidDataException();
					}
					int num = binaryReader.ReadInt32();
					for (int i = 0; i < num; i++)
					{
						dictionary.Add(binaryReader.ReadString(), binaryReader.ReadString());
					}
					num = binaryReader.ReadInt32();
					for (int j = 0; j < num; j++)
					{
						string key = binaryReader.ReadString();
						Rule rule = new Rule();
						rule.Hash = binaryReader.ReadString();
						rule.Users = new string[binaryReader.ReadInt32()];
						Rule rule2 = rule;
						for (int k = 0; k < rule2.Users.Length; k++)
						{
							rule2.Users[k] = binaryReader.ReadString();
						}
						dictionary2.Add(key, rule2);
					}
					if (binaryReader.ReadString() != "END")
					{
						throw new InvalidDataException();
					}
				}
			}
			catch (FileNotFoundException)
			{
			}
			catch (DirectoryNotFoundException)
			{
			}
			users = dictionary;
			locks = dictionary2;
		}

		private static void SaveAccess(Dictionary<string, string> accounts, Dictionary<string, Rule> map)
		{
			Directory.CreateDirectory(Path.GetDirectoryName(Store));
			string text = Store + "." + Guid.NewGuid().ToString("N");
			try
			{
				using (BinaryWriter binaryWriter = new BinaryWriter(File.Open(text, FileMode.CreateNew, FileAccess.Write, FileShare.None)))
				{
					binaryWriter.Write("QS1");
					binaryWriter.Write(accounts.Count);
					foreach (KeyValuePair<string, string> account in accounts)
					{
						binaryWriter.Write(account.Key);
						binaryWriter.Write(account.Value);
					}
					binaryWriter.Write(map.Count);
					foreach (KeyValuePair<string, Rule> item in map)
					{
						Rule value = item.Value;
						binaryWriter.Write(item.Key);
						binaryWriter.Write(value.Hash);
						binaryWriter.Write(value.Users.Length);
						string[] array = value.Users;
						foreach (string value2 in array)
						{
							binaryWriter.Write(value2);
						}
					}
					binaryWriter.Write("END");
				}
				if (File.Exists(Store))
				{
					File.Replace(text, Store, null);
				}
				else
				{
					File.Move(text, Store);
				}
				users = accounts;
				locks = map;
			}
			finally
			{
				if (File.Exists(text))
				{
					File.Delete(text);
				}
			}
		}

		private static string Digest(string password, string hash)
		{
			byte[] array = new byte[16];
			if (hash == "")
			{
				if (password.Length < 6 || password.Length > 128 || string.IsNullOrWhiteSpace(password))
				{
					throw new IOException("密码需为 6 至 128 个字符");
				}
				using (RandomNumberGenerator randomNumberGenerator = RandomNumberGenerator.Create())
				{
					randomNumberGenerator.GetBytes(array);
				}
			}
			else
			{
				array = Convert.FromBase64String(hash.Split('.')[0]);
			}
			using (Rfc2898DeriveBytes rfc2898DeriveBytes = new Rfc2898DeriveBytes(password, array, 150000, HashAlgorithmName.SHA256))
			{
				return Convert.ToBase64String(array) + "." + Convert.ToBase64String(rfc2898DeriveBytes.GetBytes(32));
			}
		}

		private static string Cookie(HttpCtx c)
		{
			string[] array = c.Req.Header("Cookie", "").Split(';');
			foreach (string text in array)
			{
				string text2 = text.Trim();
				if (text2.StartsWith((c.Req.S is SslStream?"QSAccess=":"QLAccess="), StringComparison.Ordinal))
				{
					return text2.Substring(9);
				}
			}
			return "";
		}

		private static Session Current(HttpCtx c)
		{
			Session value;
			if (!sessions.TryGetValue(Cookie(c), out value) || value.Ip != c.Req.RemoteIp)
			{
				return null;
			}
			value.Last = DateTime.UtcNow;
			return value;
		}

		internal static bool HasGlobalSession(HttpCtx c)
		{
			Session value = Current(c);
			return value != null && value.Global;
		}

		internal static void ClearGlobalSessions()
		{
			lock (accessLock)
			{
				foreach (Session session in sessions.Values)
				{
					session.Global = false;
				}
			}
		}

		private static string Scope(HttpCtx c, string header, string query)
		{
			if (c.Req.Header("Sec-Fetch-Dest", "") == "document")
			{
				return "";
			}
			string text = c.Req.Header(header, "");
			if (text == "" && c.Req.Path.StartsWith("/files/"))
			{
				int num = c.Req.RawPath.IndexOf('?');
				if (num >= 0)
				{
					string[] array = c.Req.RawPath.Substring(num + 1).Split('&');
					foreach (string text2 in array)
					{
						if (text2.StartsWith(query + "=", StringComparison.Ordinal))
						{
							text = text2.Substring(query.Length + 1);
						}
					}
				}
			}
			Guid result;
			if (!Guid.TryParseExact(text, "N", out result))
			{
				return "";
			}
			return text;
		}

		private static void ReplaceSession(HttpCtx c, Session s)
		{
			sessions.Remove(Cookie(c));
			string text = "";
			if (s != null)
			{
				if (sessions.Count >= 2048)
				{
					sessions.Remove(sessions.OrderBy((KeyValuePair<string, Session> x) => x.Value.Last).First().Key);
				}
				text = Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N");
				sessions.Add(text, s);
			}
			c.Resp.Headers.Add(new KeyValuePair<string, string>("Set-Cookie", (c.Req.S is SslStream?"QSAccess=":"QLAccess=") + text + "; Path=/; HttpOnly; SameSite=Lax" + ((c.Req.S is SslStream) ? "; Secure" : "") + ((s == null) ? "; Max-Age=0" : "")));
		}

		[DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
		private static extern uint GetLongPathName(string path, StringBuilder name, uint capacity);

		private static string AccessKey(string path)
		{
			if (string.IsNullOrEmpty(path))
			{
				throw new IOException("路径无效");
			}
			string fullPath = Path.GetFullPath(path);
			string pathRoot = Path.GetPathRoot(fullPath);
			string text = pathRoot;
			string[] array = fullPath.Substring(pathRoot.Length).Split(new char[1] { Path.DirectorySeparatorChar }, StringSplitOptions.RemoveEmptyEntries);
			foreach (string text2 in array)
			{
				Check(text2);
				text = Path.Combine(text, text2);
				if (!File.Exists(text) && !Directory.Exists(text))
				{
					continue;
				}
				Plain(text);
				if (Path.DirectorySeparatorChar == '\\' && text2.Contains("~"))
				{
					StringBuilder stringBuilder = new StringBuilder(32768);
					uint longPathName = GetLongPathName(text, stringBuilder, 32768u);
					if (longPathName == 0 || longPathName >= 32768 || !string.Equals(text, stringBuilder.ToString(), StringComparison.OrdinalIgnoreCase))
					{
						throw new IOException("请使用完整文件名");
					}
				}
			}
			return Key(fullPath);
		}

		private static bool Inside(string child, string parent)
		{
			if (!(child == parent))
			{
				return child.StartsWith(parent + Path.DirectorySeparatorChar, StringComparison.Ordinal);
			}
			return true;
		}

		internal static void Demand(HttpCtx c, string path, bool tree = false, bool changing = false)
		{
			string key = AccessKey(path);
			bool flag = c.Cfg.Visitors.CanReadProtected(c);
			lock (accessLock)
			{
				LoadAccess();
				string text = Key(Store);
				string text2 = Key(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LanDisk"));
				if (Inside(key, text2) || (tree && Inside(text2, key)))
				{
					throw new IOException("禁止操作证书目录");
				}
				if (key == text || key.StartsWith(text + ".", StringComparison.Ordinal) || (tree && Inside(text, key)))
				{
					throw new IOException("禁止操作权限配置文件");
				}
				Session session = Current(c);
				if (locks.Count == 0)
				{
					return;
				}
				KeyValuePair<string, Rule>[] array = (from x in locks
					where Inside(key, x.Key) || (tree && Inside(x.Key, key))
					orderby x.Key.Length
					select x).ToArray();
				if (changing && array.Any((KeyValuePair<string, Rule> x) => Inside(x.Key, key)))
				{
					throw new IOException("请先解除此项目及子项的访问限制");
				}
				if (flag)
				{
					return;
				}
				if (session != null && c.Visit == null)
				{
					string key2 = c.Req.Method + " " + c.Req.RawPath;
					if (c.Req.Header("X-QS-Visit","")=="" && session.Pending.TryGetValue(key2, out c.Visit))
					{
						session.Pending.Remove(key2);
					}
					else
					{
						c.Visit = Scope(c, "X-QS-Visit", "qsVisit");
					}
				}
				string action = Scope(c, "X-QS-Action", "qsAction");
				string text3 = VisitorGate.DeviceKey(c);
				KeyValuePair<string, Rule>[] array2 = array;
				for (int num = 0; num < array2.Length; num++)
				{
					KeyValuePair<string, Rule> keyValuePair = array2[num];
					Rule value = keyValuePair.Value;
					if ((!(text3 != "") || !value.Users.Contains(text3)) && (session == null || !(session.User != "") || !value.Users.Contains(session.User)))
					{
						string fileName = Path.GetFileName(keyValuePair.Key);
						bool flag2 = value.Users.Any((string name) => !Device(name));
						if (value.Hash == "")
						{
							throw new Challenge(flag2 ? "login" : "denied", "login-" + value.Id, fileName);
						}
						if (session == null || (!session.Has(c.Visit, value.Id) && !session.Has(action, value.Id)))
						{
							throw new Challenge(flag2 ? "either" : "password", value.Id, fileName);
						}
					}
				}
			}
		}

		internal static void TicketPost(HttpCtx c)
		{
			lock (accessLock)
			{
				Session session = Current(c);
				if (session != null && !string.IsNullOrEmpty(c.Visit))
				{
					session.Pending["POST " + c.Req.RawPath] = c.Visit;
				}
			}
		}

		internal static bool AllowedPath(HttpCtx c, string path, bool changing = false)
		{
			try
			{
				Demand(c, path, changing, changing);
				return true;
			}
			catch
			{
				return false;
			}
		}

		private static string AccessApi(HttpCtx c, Dictionary<string, object> b)
		{
			string text = Read(b, "op");
			string user = Read(b, "user").Trim();
			string text2 = Read(b, "password");
			string id = Read(b, "id");
			object obj;
			switch (text)
			{
			case "verify":
			{
				string value = null;
				Rule rule = null;
				lock (accessLock)
				{
					LoadAccess();
					DateTime now = DateTime.UtcNow;
					DateTime value2;
					if (retry.TryGetValue(c.Req.RemoteIp, out value2) && value2 > now)
					{
						throw new IOException("请稍后重试");
					}
					if (retry.Count > 256)
					{
						string[] array = (from x in retry
							where x.Value <= now
							select x.Key).ToArray();
						foreach (string key in array)
						{
							retry.Remove(key);
						}
					}
					retry[c.Req.RemoteIp] = now.AddSeconds(1.0);
					if (id == "global")
					{
						if (c.Cfg.Password == "" || text2 != c.Cfg.Password)
						{
							throw new IOException("共享密码错误");
						}
						retry.Remove(c.Req.RemoteIp);
						Session globalSession = Current(c);
						if (globalSession == null)
						{
							globalSession = new Session();
							globalSession.Ip = c.Req.RemoteIp;
						}
						globalSession.Global = true;
						ReplaceSession(c, globalSession);
						return "{\"ok\":true}";
					}
					if (id.StartsWith("login-", StringComparison.Ordinal))
					{
						if (!Device(user))
						{
							users.TryGetValue(user, out value);
						}
					}
					else
					{
						rule = locks.Values.FirstOrDefault((Rule x) => x.Id == id);
						if (rule != null)
						{
							value = rule.Hash;
						}
					}
				}
				if (text2.Length > 128 || string.IsNullOrEmpty(value))
				{
					throw new IOException("账号或密码错误");
				}
				string text3 = Digest(text2, value);
				int num2 = 0;
				for (int num3 = 0; num3 < text3.Length; num3++)
				{
					num2 |= text3[num3] ^ value[num3];
				}
				if (num2 != 0)
				{
					throw new IOException("账号或密码错误");
				}
				lock (accessLock)
				{
					retry.Remove(c.Req.RemoteIp);
					Session session = Current(c);
					Session session2 = session;
					if (session2 == null)
					{
						Session session3 = new Session();
						session3.Ip = c.Req.RemoteIp;
						session2 = session3;
					}
					Session session4 = session2;
					if (rule != null)
					{
						if (!locks.Values.Contains(rule))
						{
							throw new IOException("规则已更新，请重试");
						}
						string text4 = Scope(c, "X-QS-Action", "qsAction");
						if (text4 == "")
						{
							throw new IOException("请重新发起访问");
						}
						session4.Allow(text4, id);
					}
					else
					{
						if (!users.ContainsKey(user) || users[user] != value)
						{
							throw new IOException("账号已更新");
						}
						HashSet<string> hashSet = new HashSet<string>(from x in locks.Values
							where x.Users.Contains(user)
							select x.Id);
						if (id != "login-any" && !hashSet.Contains(id.Substring(6)))
						{
							throw new IOException("此账号未获全部所需授权，请联系共享主机");
						}
						Session session5 = new Session();
						session5.Ip = c.Req.RemoteIp;
						session5.User = user;
						session4 = session5;
						string key2 = Scope(c, "X-QS-Action", "qsAction");
						if (session != null && session.Grants.ContainsKey(key2))
						{
							session4.Grants[key2] = session.Grants[key2];
						}
					}
					string text5 = Read(b, "landing");
					if (text5.StartsWith("/files/") || text5.StartsWith("/t/") || text5.StartsWith("/api/selection.zip?"))
					{
						if (session4.Pending.Count >= 16)
						{
							session4.Pending.Clear();
						}
						session4.Pending["GET " + text5] = Scope(c, "X-QS-Action", "qsAction");
					}
					if (session4 != session)
					{
						ReplaceSession(c, session4);
					}
					return "{\"ok\":true}";
				}
			}
			case "policy":
			case "setPolicy":
				if (VisitorGate.Admin(c))
				{
					obj = c.Cfg.Visitors.OnlineDevices();
					break;
				}
				goto default;
			default:
				obj = null;
				break;
			}
			Dictionary<string, string> dictionary = (Dictionary<string, string>)obj;
			lock (accessLock)
			{
				LoadAccess();
				switch (text)
				{
				case "release":
				{
					Session session6 = Current(c);
					if (session6 != null)
					{
						session6.Grants.Remove(Scope(c, "X-QS-Action", "qsAction"));
					}
					return "{\"ok\":true}";
				}
				case "logout":
					ReplaceSession(c, null);
					return "{\"ok\":true}";
				case "session":
				{
					Session session7 = Current(c);
					return "{\"ok\":true,\"legacy\":" + (users.Keys.Any((string x) => !Device(x)) ? "true" : "false") + ",\"user\":" + Q((session7 == null) ? "" : session7.User) + ",\"active\":" + ((session7 == null) ? "false" : "true") + "}";
				}
				default:
				{
					if (!VisitorGate.Admin(c))
					{
						throw new IOException("仅共享主机可设置访问权限");
					}
					if (text == "account")
					{
						if (user.Length < 1 || user.Length > 40 || user.Any(char.IsControl))
						{
							throw new IOException("请填写有效账号（最多 40 字）");
						}
						Dictionary<string, string> dictionary2 = new Dictionary<string, string>(users);
						if (Read(b, "remove") == "yes")
						{
							if (locks.Values.Any((Rule r) => r.Users.Contains(user)))
							{
								throw new IOException("请先取消该账号的文件夹授权");
							}
							dictionary2.Remove(user);
						}
						else
						{
							if (dictionary2.ContainsKey(user) && Read(b, "reset") != "yes")
							{
								throw new IOException("账号已存在");
							}
							dictionary2[user] = Digest(text2, "");
						}
						SaveAccess(dictionary2, locks);
						string[] array2 = (from x in sessions
							where x.Value.User == user
							select x.Key).ToArray();
						foreach (string key3 in array2)
						{
							sessions.Remove(key3);
						}
						return "{\"ok\":true}";
					}
					string path = Resolve(c.Cfg, Read(b, "src"));
					string k = AccessKey(path);
					Rule value3;
					if (!locks.TryGetValue(k, out value3))
					{
						value3 = new Rule();
					}
					bool flag = Directory.Exists(path);
					if (text == "policy")
					{
						return "{\"ok\":true,\"devices\":" + DeviceList(dictionary, value3) + ",\"folder\":" + (flag ? "true" : "false") + ",\"locked\":" + ((value3.Hash != "") ? "true" : "false") + ",\"users\":[" + string.Join(",", users.Keys.Where((string x) => !Device(x)).Select(Q).ToArray()) + "],\"selected\":[" + string.Join(",", value3.Users.Select(Q).ToArray()) + "]}";
					}
					List<object> list = b["selected"] as List<object>;
					if (list == null || list.Any((object x) => !(x is string)))
					{
						throw new IOException("授权账号无效");
					}
					Dictionary<string, string> dictionary3 = new Dictionary<string, string>(users);
					foreach (string item in list)
					{
						if (Device(item))
						{
							if (dictionary.ContainsKey(item))
							{
								dictionary3[item] = dictionary[item];
							}
							else if (!value3.Users.Contains(item))
							{
								throw new IOException("所选设备已离线，请刷新在线列表");
							}
						}
						else if (!users.ContainsKey(item))
						{
							throw new IOException("账号不存在");
						}
					}
					Rule rule2 = new Rule();
					rule2.Users = list.Cast<string>().Distinct().ToArray();
					rule2.Hash = ((Read(b, "clear") == "yes") ? "" : ((text2 == "") ? value3.Hash : Digest(text2, "")));
					Rule rule3 = rule2;
					Dictionary<string, Rule> dictionary4 = new Dictionary<string, Rule>(locks);
					if (rule3.Users.Length == 0 && rule3.Hash == "")
					{
						dictionary4.Remove(k);
					}
					else
					{
						dictionary4[k] = rule3;
					}
					foreach (KeyValuePair<string, Rule> pair in dictionary4.Where((KeyValuePair<string, Rule> x) => Inside(k, x.Key) || Inside(x.Key, k)))
					{
						Func<KeyValuePair<string, Rule>, bool> predicate = delegate(KeyValuePair<string, Rule> x)
						{
							KeyValuePair<string, Rule> keyValuePair = pair;
							return Inside(keyValuePair.Key, x.Key) && x.Value.Hash == "" && x.Value.Users.Length > 0;
						};
						string[][] ancestors = (from x in dictionary4.Where(predicate)
							select x.Value.Users).ToArray();
						if (ancestors.Length > 0 && !ancestors[0].Any((string name) => ancestors.All((string[] a) => a.Contains(name))))
						{
							throw new IOException("与上下级目录没有共同的授权账号，请调整勾选");
						}
					}
					string[] array3 = dictionary3.Keys.Where(Device).ToArray();
					foreach (string key4 in array3)
					{
						if (!dictionary4.Values.Any((Rule r) => r.Users.Contains(key4)))
						{
							dictionary3.Remove(key4);
						}
					}
					SaveAccess(dictionary3, dictionary4);
					return "{\"ok\":true}";
				}
				}
			}
		}

		internal static string AccountName(HttpCtx c)
		{
			lock (accessLock)
			{
				Session session = Current(c);
				return (session == null) ? "" : session.User;
			}
		}

		private static bool Device(string id)
		{
			if (id.Length == 71)
			{
				return id.StartsWith("device:", StringComparison.Ordinal);
			}
			return false;
		}

		private static string DeviceJson(string id, string description, bool online)
		{
			string[] array = description.Split(new char[1] { '|' }, 3);
			return "{\"key\":" + Q(id) + ",\"kind\":" + Q(array[0]) + ",\"ip\":" + Q(array[1]) + ",\"name\":" + Q(array[2]) + ",\"online\":" + (online ? "true" : "false") + "}";
		}

		private static string DeviceList(Dictionary<string, string> active, Rule old)
		{
			List<string> list = new List<string>();
			foreach (KeyValuePair<string, string> item in active)
			{
				list.Add(DeviceJson(item.Key, item.Value, true));
			}
			foreach (string item2 in old.Users.Where((string x) => Device(x) && !active.ContainsKey(x)))
			{
				list.Add(DeviceJson(item2, users[item2], false));
			}
			return "[" + string.Join(",", list.ToArray()) + "]";
		}

		internal static string EnterFolder(HttpCtx c, Dictionary<string, object> b, string src, string rel)
		{
			if (!Directory.Exists(src))
			{
				throw new IOException("目录不可用");
			}
			string text = Read(b, "landing");
			if (!text.StartsWith("/files/", StringComparison.Ordinal) || Uri.UnescapeDataString(text.Split('?')[0].Substring(7)).TrimEnd('/') != rel)
			{
				throw new IOException("目录地址不匹配");
			}
			string text2 = Scope(c, "X-QS-Action", "qsAction");
			lock (accessLock)
			{
				Session session = Current(c);
				if (session != null && session.Grants.ContainsKey(text2) && Scope(c,"X-QS-Visit","qsVisit")!=text2)
				{
					if (session.Pending.Count >= 16)
					{
						session.Pending.Clear();
					}
					session.Pending["GET " + text] = text2;
				}
			}
			return "{\"ok\":true}";
		}
	}
	internal static class Media8
	{
		private static readonly object gate = new object();

		private static readonly object videoGate = new object();

		private static readonly System.Threading.SemaphoreSlim workers270=new System.Threading.SemaphoreSlim(2);
 static readonly SemaphoreSlim previewSlots273=new SemaphoreSlim(2);
 static void Run270(string exe,string args,int timeout){
  using(var p=Process.Start(new ProcessStartInfo(exe,args){UseShellExecute=false,CreateNoWindow=true})){
   if(!p.WaitForExit(timeout)){p.Kill();p.WaitForExit();throw new IOException("解码超时，请降低画质");}
   if(p.ExitCode!=0)throw new IOException("无法解码该文件，请尝试原片播放");
  }
 }
 internal static void Play270(HttpCtx c,string path){
  string work=Path.Combine(Path.GetTempPath(),"qs270-"+Guid.NewGuid().ToString("N"));
  bool acquired=false;
  try{
   string ext=Path.GetExtension(path).TrimStart('.').ToLowerInvariant();
   if(ext==""||!"mp4 mov webm m4v avi mkv flv wmv mpg mpeg ts m2ts mts vob 3gp 3g2 ogv asf rm rmvb f4v mxf divx hevc h265 h264 av1 mp3 m4a wav ogg opus aac flac wma aiff aif ape alac ac3 dts amr mka caf au oga mp2 weba wv tak tta".Split(' ').Contains(ext))throw new IOException("格式不支持");
   string ff=Tool();if(ff=="")throw new IOException("主机缺少 ffmpeg.exe");
   string probe=Path.Combine(Path.GetDirectoryName(ff),"ffprobe.exe");if(!File.Exists(probe))throw new IOException("请在 FFmpeg 旁放置 ffprobe.exe");
   Directory.CreateDirectory(work);
   string key=c.Req.RawPath.Split('?')[1].Split('&')[0].Substring(7);
   string input=" -protocol_whitelist file -format_whitelist mov,matroska,webm,avi,flv,asf,mpeg,mpegts,ogg,rm,mxf,hevc,h264,av1,mp3,wav,aac,flac,aiff,ape,ac3,dts,amr,caf,au,mpc,wv,tak,tta -i \""+path+"\" ";
   // Preview one frame using the same authorised path as normal playback.
   if(key.StartsWith("p",StringComparison.Ordinal)){
    int ms;
    if(!int.TryParse(key.Substring(1),NumberStyles.None,CultureInfo.InvariantCulture,out ms)||ms<0)throw new IOException("预览位置无效");
    if(!previewSlots273.Wait(250)){c.Resp.Code=503;c.Resp.Status="Busy";return;}
    try{
     string frame=Path.Combine(work,"frame.jpg");
     Run270(ff,"-nostdin -v error -threads 2 -ss "+(ms/1000.0).ToString("0.###",CultureInfo.InvariantCulture)+input+" -map 0:V:0 -frames:v 1 -an -sn -dn -vf \"scale=320:180:force_original_aspect_ratio=decrease:force_divisible_by=2,setsar=1\" -c:v mjpeg -threads 1 -q:v 5 -update 1 \""+frame+"\"",6000);
     c.Resp.Body=File.ReadAllBytes(frame);
     c.Resp.Headers.Add(new KeyValuePair<string,string>("Content-Type","image/jpeg"));
     c.Resp.Headers.Add(new KeyValuePair<string,string>("Cache-Control","private, no-store"));
     return;
    }finally{previewSlots273.Release();}
   }
   acquired=workers270.Wait(15000);if(!acquired)throw new IOException("主机解码繁忙，请重试");
   string info=Path.Combine(work,"meta.json");
   Run270(probe,"-v error -show_entries format=duration:stream=index,codec_type,codec_name,width,height,duration:stream_disposition=attached_pic -of json -o \""+info+"\""+input,10000);
   var data=(Dictionary<string,object>)MiniJson.Parse(File.ReadAllText(info));
   int v=-1,a=-1;double duration=0;
   foreach(var obj in ((List<object>)data["streams"]).Concat(new object[]{data["format"]})){
    var item=(Dictionary<string,object>)obj;object val;double seconds;
    if(item.TryGetValue("duration",out val)&&double.TryParse(val.ToString(),NumberStyles.Float,CultureInfo.InvariantCulture,out seconds))duration=Math.Max(duration,seconds);
    if(!item.ContainsKey("codec_type"))continue;
    if((string)item["codec_type"]=="audio"&&a<0)a=Convert.ToInt32(item["index"]);
    if((string)item["codec_type"]=="video"&&v<0&&(!item.TryGetValue("disposition",out val)||Convert.ToInt32(((Dictionary<string,object>)val)["attached_pic"])==0))v=Convert.ToInt32(item["index"]);
   }
   if(v<0&&a<0||duration<=0)throw new IOException("未识别到可播放轨道或时长，请切换原片");
   if(key=="info"){
    c.Resp.Headers.Add(new KeyValuePair<string,string>("Content-Type","application/json"));
    c.Resp.Body=Encoding.UTF8.GetBytes("{\"duration\":"+duration.ToString(CultureInfo.InvariantCulture)+",\"video\":"+v+",\"audio\":"+a+"}");return;
   }
   int chunk;bool low=key.StartsWith("l");
   if(!int.TryParse(key.Substring(1),out chunk)||chunk<0||chunk*3.0>=duration)throw new IOException("分段超出范围");
   string audio=Path.Combine(work,"audio.raw");
   string args="-nostdin -v error -threads 4 -ss "+(chunk*3L)+input;
   if(v>=0)args+=" -map 0:"+v+" -t 3 -vf \"fps="+(low?15:24)+",scale="+(low?"640:360":"960:540")+":force_original_aspect_ratio=decrease:force_divisible_by=2,setsar=1\" -c:v mjpeg -threads 2 -q:v "+(low?8:5)+" -f image2 \""+Path.Combine(work,"%03d.jpg")+"\"";
   if(a>=0)args+=" -map 0:"+a+" -t 3 -af aresample=async=1:first_pts=0 -ar 44100 -ac 2 -f s16le \""+audio+"\"";
   Run270(ff,args,30000);
   var frames=Directory.GetFiles(work,"*.jpg").OrderBy(x=>x).ToArray();
   if(frames.Length==0&&(!File.Exists(audio)||new FileInfo(audio).Length==0))throw new IOException("当前片段没有可读取的数据");
   var stream=new FileStream(work+".bin",FileMode.CreateNew,FileAccess.ReadWrite,FileShare.None,65536,FileOptions.DeleteOnClose);
   try{
    var writer=new BinaryWriter(stream);writer.Write(frames.Length);
    foreach(string f in frames){using(var src=File.OpenRead(f)){writer.Write((int)src.Length);src.CopyTo(stream);}}
    if(File.Exists(audio))using(var src=File.OpenRead(audio))src.CopyTo(stream);
    stream.Position=0;c.Resp.StreamCount=stream.Length;c.Resp.Stream=stream;c.Resp.Headers.Add(new KeyValuePair<string,string>("Content-Type","application/octet-stream"));
   }catch{stream.Dispose();throw;}
  }catch(Exception e){c.Resp.Code=415;c.Resp.Status="Unsupported Media Type";c.Resp.Body=Encoding.UTF8.GetBytes(e is IOException&&!e.Message.Contains("\\")?e.Message:"主机解码失败，请检查媒体文件");}
  finally{if(acquired)workers270.Release();try{foreach(string f in Directory.GetFiles(work))if(!f.EndsWith("pack.bin"))File.Delete(f);Directory.Delete(work,false);}catch{}}
 }
 private static string Tool()
		{
			string[] array = new string[2]
			{
				Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ffmpeg.exe"),
				"D:\\3fpg\\ffmpeg.exe"
			};
			foreach (string text in array)
			{
				if (File.Exists(text))
				{
					return text;
				}
			}
			return "";
		}

		public static string Get(string path, bool thumb)
		{
			string text = Tool();
			if (text == "")
			{
				throw new IOException("本机缺少 FFmpeg");
			}
			string text2 = Path.GetExtension(path).ToLowerInvariant();
			if (!("|.mp4|.mov|.avi|.webm|.m4v|.mkv|.flv|" + (thumb ? ".png|.jpg|.jpeg|.webp|.heic|.avif|.gif|.bmp|.tif|.tiff|" : "")).Contains("|" + text2 + "|") || text2 == "")
			{
				throw new IOException("不支持该格式");
			}
			FileInfo fileInfo = new FileInfo(path);
			string text3;
			using (SHA256 sHA = SHA256.Create())
			{
				text3 = BitConverter.ToString(sHA.ComputeHash(Encoding.UTF8.GetBytes(fileInfo.FullName + "|" + fileInfo.Length + "|" + fileInfo.LastWriteTimeUtc.Ticks))).Replace("-", "");
			}
			string text4 = Path.Combine(Path.GetTempPath(), "QuickShare-Preview8");
			Directory.CreateDirectory(text4);
			string text5 = Path.Combine(text4, text3 + (thumb ? ".jpg" : "-smooth266.mp4"));
			if (File.Exists(text5))
			{
				return text5;
			}
			lock (thumb ? gate : videoGate)
			{
				if (File.Exists(text5))
				{
					return text5;
				}
				FileInfo[] files = new DirectoryInfo(text4).GetFiles();
				Array.Sort(files, (FileInfo x, FileInfo y) => y.LastWriteTimeUtc.CompareTo(x.LastWriteTimeUtc));
				long num = 0L;
				FileInfo[] array = files;
				foreach (FileInfo fileInfo2 in array)
				{
					try
					{
						num += fileInfo2.Length;
						if (num > 1073741824 || fileInfo2.LastWriteTimeUtc < DateTime.UtcNow.AddDays(-2.0))
						{
							fileInfo2.Delete();
						}
					}
					catch
					{
					}
				}
				string text6 = Path.Combine(text4, Guid.NewGuid().ToString("N") + Path.GetExtension(text5));
				try
				{
					string text7 = "-nostdin -hide_banner -loglevel error -protocol_whitelist file -threads 3 -i \"" + fileInfo.FullName + "\" -map 0:V:0 -sn -dn -map_metadata -1 ";
					text7 = ((!thumb) ? (text7 + "-map 0:a:0? -vf \"scale=1280:720:force_original_aspect_ratio=decrease:force_divisible_by=2,fps=30,format=yuv420p\" -c:v libx264 -threads 3 -preset veryfast -crf 24 -maxrate 3000k -bufsize 4500k -g 60 -keyint_min 30 -c:a aac -ac 2 -b:a 128k -movflags +faststart ") : (text7 + "-frames:v 1 -vf \"scale=360:240:force_original_aspect_ratio=decrease\" -q:v 4 -threads 1 "));
					ProcessStartInfo processStartInfo = new ProcessStartInfo(text, text7 + "\"" + text6 + "\"");
					processStartInfo.UseShellExecute = false;
					processStartInfo.CreateNoWindow = true;
					using (Process process = Process.Start(processStartInfo))
					{
						if (!process.WaitForExit(thumb ? 15000 : 240000))
						{
							process.Kill();
							throw new IOException("转换超时，请下载原片");
						}
						if (process.ExitCode != 0 || !File.Exists(text6))
						{
							throw new IOException("此文件无法转换，请下载查看");
						}
					}
					File.Move(text6, text5);
					return text5;
				}
				finally
				{
					try
					{
						if (File.Exists(text6))
						{
							File.Delete(text6);
						}
					}
					catch
					{
					}
				}
			}
		}

		public static string Listing(Config cfg, string rel)
		{
			string text = FileActions.Resolve(cfg, rel);
			StringBuilder stringBuilder = new StringBuilder("{\"ok\":true,\"files\":[");
			bool flag = false;
			foreach (FileSystemInfo item in new DirectoryInfo(text).EnumerateFileSystemInfos())
			{
				try
				{
					if (!FileActions.RecycleFolder(item.FullName))
					{
						bool flag2 = item is DirectoryInfo;
						long value = (flag2 ? 0 : ((FileInfo)item).Length);
						DateTime lastWriteTimeUtc = item.LastWriteTimeUtc;
						if (flag)
						{
							stringBuilder.Append(",");
						}
						flag = true;
						stringBuilder.Append("[").Append(MiniJson.Q(item.Name)).Append(flag2 ? ",true," : ",false,")
							.Append(value)
							.Append(",")
							.Append(lastWriteTimeUtc.Ticks)
							.Append(",")
							.Append(MiniJson.Q(lastWriteTimeUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm")))
							.Append("]");
					}
				}
				catch (IOException)
				{
				}
				catch (UnauthorizedAccessException)
				{
				}
			}
			return stringBuilder.Append("],\"capacity\":").Append(Pages.DiskCapacity(text)).Append("}")
				.ToString();
		}
	}
	internal static class MediaProperties
	{
		private static readonly CultureInfo CI = CultureInfo.InvariantCulture;

		private static readonly object probeLock = new object();

		private static string Value(Dictionary<string, object> row, string key)
		{
			object value;
			if (row == null || !row.TryGetValue(key, out value) || value == null)
			{
				return "";
			}
			string text = Convert.ToString(value, CI);
			if (!(text == "N/A") && !(text == "unknown"))
			{
				return text;
			}
			return "";
		}

		private static double Number(string s)
		{
			double result;
			if (!double.TryParse(s, NumberStyles.Float, CI, out result) || !(result > 0.0) || double.IsInfinity(result))
			{
				return 0.0;
			}
			return result;
		}

		private static string Rate(double bps)
		{
			if (!(bps > 0.0))
			{
				return "";
			}
			return (bps / 1000.0).ToString("0.##", CI) + " kbps";
		}

		private static string Duration(double seconds)
		{
			if (seconds <= 0.0 || seconds >= TimeSpan.MaxValue.TotalSeconds)
			{
				return "";
			}
			TimeSpan timeSpan = TimeSpan.FromSeconds(seconds);
			return ((long)timeSpan.TotalHours).ToString("00") + ":" + timeSpan.Minutes.ToString("00") + ":" + timeSpan.Seconds.ToString("00") + ((timeSpan.TotalSeconds < 1.0) ? ("." + timeSpan.Milliseconds.ToString("000")) : "");
		}

		private static string Channels(double n)
		{
			if (!(n > 0.0))
			{
				return "";
			}
			return n.ToString(CI) + ((n == 1.0) ? "（单声道）" : ((n == 2.0) ? "（立体声）" : ""));
		}

		private static void Add(Dictionary<string, string> d, string name, string value)
		{
			if (!string.IsNullOrEmpty(value))
			{
				d[name] = value;
			}
		}

		private static string Probe(string file)
		{
			string text = new string[2]
			{
				Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ffprobe.exe"),
				"D:\\3fpg\\ffprobe.exe"
			}.FirstOrDefault(File.Exists);
			if (text == null)
			{
				return "";
			}
			string arguments = "-v error -protocol_whitelist file -probesize 8388608 -analyzeduration 5000000 -show_entries format=duration,bit_rate:stream=codec_type,codec_name,width,height,avg_frame_rate,r_frame_rate,bit_rate,channels,sample_rate,pix_fmt,duration:stream_disposition=attached_pic -of json -i \"" + file + "\"";
			lock (probeLock)
			{
				using (Process process = new Process())
				{
					process.StartInfo = new ProcessStartInfo(text, arguments)
					{
						UseShellExecute = false,
						CreateNoWindow = true,
						RedirectStandardOutput = true,
						RedirectStandardError = true
					};
					StringBuilder output = new StringBuilder();
					process.OutputDataReceived += delegate(object sender, DataReceivedEventArgs e)
					{
						if (e.Data != null && output.Length < 524288)
						{
							output.AppendLine(e.Data);
						}
					};
					process.ErrorDataReceived += delegate
					{
					};
					process.Start();
					process.BeginOutputReadLine();
					process.BeginErrorReadLine();
					if (!process.WaitForExit(8000))
					{
						try
						{
							process.Kill();
						}
						catch
						{
						}
						return "";
					}
					process.WaitForExit();
					return (process.ExitCode == 0) ? output.ToString() : "";
				}
			}
		}

		private static object Invoke(object obj, string name, params object[] args)
		{
			return obj.GetType().InvokeMember(name, BindingFlags.InvokeMethod, null, obj, args);
		}

		private static double Property(object item, string name)
		{
			try
			{
				return Number(Convert.ToString(Invoke(item, "ExtendedProperty", "System." + name), CI));
			}
			catch
			{
				return 0.0;
			}
		}

		private static void ShellData(string file, bool picture, bool video, Dictionary<string, string> d)
		{
			object obj = null;
			object obj2 = null;
			object obj3 = null;
			try
			{
				obj = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
				obj2 = Invoke(obj, "NameSpace", Path.GetDirectoryName(file));
				obj3 = Invoke(obj2, "ParseName", Path.GetFileName(file));
				if (picture || video)
				{
					double num = Property(obj3, picture ? "Image.HorizontalSize" : "Video.FrameWidth");
					double num2 = Property(obj3, picture ? "Image.VerticalSize" : "Video.FrameHeight");
					if (num > 0.0 && num2 > 0.0)
					{
						d[picture ? "宽度" : "帧宽度"] = num + " px";
						d[picture ? "高度" : "帧高度"] = num2 + " px";
					}
				}
				if (picture)
				{
					return;
				}
				Add(d, "时长", Duration(Property(obj3, "Media.Duration") / 10000000.0));
				if (video)
				{
					Add(d, "数据速率", Rate(Property(obj3, "Video.EncodingBitrate")));
					Add(d, "总比特率", Rate(Property(obj3, "Video.TotalBitrate")));
					double num3 = Property(obj3, "Video.FrameRate") / 1000.0;
					if (num3 > 0.0)
					{
						d["帧速率"] = num3.ToString("0.##", CI) + " 帧/秒";
					}
				}
				Add(d, "音频比特率", Rate(Property(obj3, "Audio.EncodingBitrate")));
				Add(d, "声道", Channels(Property(obj3, "Audio.ChannelCount")));
				double num4 = Property(obj3, "Audio.SampleRate");
				if (num4 > 0.0)
				{
					d["音频采样频率"] = (num4 / 1000.0).ToString("0.000", CI) + " kHz";
				}
			}
			finally
			{
				object[] array = new object[3] { obj3, obj2, obj };
				foreach (object obj4 in array)
				{
					if (obj4 != null && Marshal.IsComObject(obj4))
					{
						Marshal.ReleaseComObject(obj4);
					}
				}
			}
		}

		internal static void Parse(string json, bool picture, Dictionary<string, string> d)
		{
			Dictionary<string, object> dictionary = MiniJson.Parse(json) as Dictionary<string, object>;
			if (dictionary == null || !dictionary.ContainsKey("streams"))
			{
				return;
			}
			List<Dictionary<string, object>> source = (dictionary["streams"] as List<object>).OfType<Dictionary<string, object>>().ToList();
			Dictionary<string, object> row = (dictionary.ContainsKey("format") ? (dictionary["format"] as Dictionary<string, object>) : null);
			Dictionary<string, object> dictionary2 = source.FirstOrDefault((Dictionary<string, object> s) => Value(s, "codec_type") == "video" && (!s.ContainsKey("disposition") || Value(s["disposition"] as Dictionary<string, object>, "attached_pic") != "1"));
			Dictionary<string, object> dictionary3 = source.FirstOrDefault((Dictionary<string, object> s) => Value(s, "codec_type") == "audio");
			if (!picture)
			{
				double num = Number(Value(row, "duration"));
				Add(d, "时长", Duration((num > 0.0) ? num : Number(Value(dictionary2 ?? dictionary3, "duration"))));
			}
			if (dictionary2 != null)
			{
				Add(d, picture ? "图像编码" : "视频编码", Value(dictionary2, "codec_name").ToUpperInvariant());
				double num2 = Number(Value(dictionary2, "width"));
				double num3 = Number(Value(dictionary2, "height"));
				if (num2 > 0.0 && num3 > 0.0)
				{
					d[picture ? "宽度" : "帧宽度"] = num2 + " px";
					d[picture ? "高度" : "帧高度"] = num3 + " px";
				}
				Add(d, "像素格式", Value(dictionary2, "pix_fmt"));
				if (!picture)
				{
					Add(d, "数据速率", Rate(Number(Value(dictionary2, "bit_rate"))));
					Add(d, "总比特率", Rate(Number(Value(row, "bit_rate"))));
					string[] array = new string[2] { "avg_frame_rate", "r_frame_rate" };
					foreach (string key in array)
					{
						string[] array2 = Value(dictionary2, key).Split('/');
						if (array2.Length == 2 && Number(array2[0]) != 0.0 && Number(array2[1]) != 0.0)
						{
							d["帧速率"] = (Number(array2[0]) / Number(array2[1])).ToString("0.##", CI) + " 帧/秒";
							break;
						}
					}
				}
			}
			if (!picture && dictionary3 != null)
			{
				Add(d, "音频编码", Value(dictionary3, "codec_name").ToUpperInvariant());
				Add(d, "音频比特率", Rate(Number(Value(dictionary3, "bit_rate"))));
				if (dictionary2 == null)
				{
					Add(d, "总比特率", Rate(Number(Value(row, "bit_rate"))));
				}
				Add(d, "声道", Channels(Number(Value(dictionary3, "channels"))));
				double num5 = Number(Value(dictionary3, "sample_rate"));
				if (num5 > 0.0)
				{
					d["音频采样频率"] = (num5 / 1000.0).ToString("0.000", CI) + " kHz";
				}
			}
		}

		public static string Read(string file)
		{
			string value = Path.GetExtension(file).TrimStart('.').ToLowerInvariant();
			bool flag = "jpg jpeg png gif webp bmp avif svg ico heic tif tiff".Split(' ').Contains(value);
			bool flag2 = "mp4 mov webm m4v avi mkv flv".Split(' ').Contains(value);
			bool flag3 = "mp3 m4a wav ogg opus aac flac".Split(' ').Contains(value);
			if (!File.Exists(file) || (!flag && !flag2 && !flag3))
			{
				throw new IOException("请选择图片、视频或音频文件");
			}
			Dictionary<string, string> dictionary = new Dictionary<string, string>();
			if (flag && new FileInfo(file).Length < 67108864)
			{
				try
				{
					using (Image image = Image.FromFile(file))
					{
						dictionary["宽度"] = image.Width + " px";
						dictionary["高度"] = image.Height + " px";
						dictionary["位深度"] = Image.GetPixelFormatSize(image.PixelFormat) + " 位";
						if (image.HorizontalResolution > 0f && image.VerticalResolution > 0f)
						{
							dictionary["分辨率"] = image.HorizontalResolution.ToString("0.##", CI) + " × " + image.VerticalResolution.ToString("0.##", CI) + " dpi";
						}
					}
				}
				catch
				{
				}
			}
			if (dictionary.Count == 0)
			{
				try
				{
					Parse(Probe(file), flag, dictionary);
				}
				catch
				{
				}
			}
			if (dictionary.Count == 0)
			{
				try
				{
					ShellData(file, flag, flag2, dictionary);
				}
				catch
				{
				}
			}
			if (dictionary.Count == 0)
			{
				dictionary["提示"] = "未读取到媒体参数。请检查文件，或将 ffprobe.exe 放在客户端旁。";
			}
			return "{\"ok\":true,\"data\":{" + string.Join(",", dictionary.Select((KeyValuePair<string, string> kv) => MiniJson.Q(kv.Key) + ":" + MiniJson.Q(kv.Value)).ToArray()) + "}}";
		}
	}
	internal static class Branding
	{
		private static readonly string FileName = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "LanDisk", "icon9.png");

		private static readonly object Gate = new object();

		private static byte[] png;

		private static string version = "default";

		public static string Version
		{
			get
			{
				lock (Gate)
				{
					return version;
				}
			}
		}

		public static byte[] Png
		{
			get
			{
				lock (Gate)
				{
					return png;
				}
			}
		}

		private static void Publish(byte[] data)
		{
			lock (Gate)
			{
				png = data;
				using (SHA256 sHA = SHA256.Create())
				{
					version = ((data == null) ? "default" : BitConverter.ToString(sHA.ComputeHash(data)).Replace("-", "").Substring(0, 20));
				}
			}
		}

		public static void Load()
		{
			try
			{
				if (!File.Exists(FileName) || new FileInfo(FileName).Length > 1048576)
				{
					return;
				}
				byte[] array = File.ReadAllBytes(FileName);
				using (MemoryStream stream = new MemoryStream(array))
				{
					using (Image image = Image.FromStream(stream))
					{
						if (image.Width == 256 && image.Height == 256 && image.RawFormat.Guid == ImageFormat.Png.Guid)
						{
							Publish(array);
						}
					}
				}
			}
			catch
			{
				Publish(null);
			}
		}

		public static void Save(string path)
		{
			if (path == null)
			{
				File.Delete(FileName);
				Publish(null);
				return;
			}
			if (new FileInfo(path).Length > 20971520)
			{
				throw new IOException("请选择不超过 20 MB 的图标图片。");
			}
			byte[] array;
			using (Image image = Decode(path))
			{
				using (Bitmap bitmap = new Bitmap(256, 256, PixelFormat.Format32bppArgb))
				{
					using (MemoryStream memoryStream = new MemoryStream())
					{
						if ((long)image.Width * (long)image.Height > 48000000)
						{
							throw new IOException("图片过大，请选择较小的图片。");
						}
						using (Graphics graphics = Graphics.FromImage(bitmap))
						{
							graphics.Clear(Color.Transparent);
							graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
							graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
							float num = 256f / (float)Math.Max(image.Width, image.Height);
							float num2 = (float)image.Width * num;
							float num3 = (float)image.Height * num;
							graphics.DrawImage(image, (256f - num2) / 2f, (256f - num3) / 2f, num2, num3);
						}
						bitmap.Save(memoryStream, ImageFormat.Png);
						array = memoryStream.ToArray();
					}
				}
			}
			Directory.CreateDirectory(Path.GetDirectoryName(FileName));
			string text = FileName + "." + Guid.NewGuid().ToString("N") + ".tmp";
			try
			{
				File.WriteAllBytes(text, array);
				if (File.Exists(FileName))
				{
					File.Replace(text, FileName, null);
				}
				else
				{
					File.Move(text, FileName);
				}
				Publish(array);
			}
			finally
			{
				if (File.Exists(text))
				{
					File.Delete(text);
				}
			}
		}

		private static Image Decode(string file)
		{
			if (Path.GetExtension(file).Equals(".ico", StringComparison.OrdinalIgnoreCase))
			{
				using (Icon icon = new Icon(file, 256, 256))
				{
					return icon.ToBitmap();
				}
			}
			return Image.FromFile(file);
		}

		public static Bitmap Preview(int size)
		{
			byte[] array = Png;
			if (array == null)
			{
				return null;
			}
			using (MemoryStream stream = new MemoryStream(array))
			{
				using (Image original = Image.FromStream(stream))
				{
					return new Bitmap(original, size, size);
				}
			}
		}

		[DllImport("user32.dll")]
		private static extern bool DestroyIcon(IntPtr handle);

		public static Icon FromBitmap(Bitmap image)
		{
			IntPtr hicon = image.GetHicon();
			try
			{
				return (Icon)Icon.FromHandle(hicon).Clone();
			}
			finally
			{
				DestroyIcon(hicon);
			}
		}
	}
	internal sealed class VisitorGate
	{
		private sealed class Visit
		{
			internal string Ip;

			internal string Name = "";

			internal string Device = "";

			internal string Kind = "other";

			internal string Hint = "";

			internal string Browser = "";

			internal bool Super;
 internal string ManagerKey = "";

			internal string ManagerName = "";

			internal DateTime ManagerLast;

			internal bool Manager;

			internal DateTime Last;

			internal int Active;

			internal HashSet<TcpClient> Clients = new HashSet<TcpClient>();
		}

		private sealed class Transfer
		{
			public string Id;

			public string Key;

			public string Ip;

			public string Device;

			public string Title;

			public string Dest;

			public string Current = "";

			public string State = "run";

			public bool Up;

			public bool Folder;

            public bool Native;
            public int Passed, Count;
			public bool LocalPause;

			public long Done;

			public long Total;

			public long Speed;

			public long Saved;

			public DateTime Seen;
		}

		private sealed class Member
		{
			internal readonly string Id = Guid.NewGuid().ToString("N");

			internal string Ip;

			internal string Name;

			internal string Account;

			internal string Device;

			internal string Kind;

			internal DateTime Seen;

			internal DateTime Sent;

			internal bool Host;
		}

		        private sealed class Relay4 {
            internal bool Live,Accepted,Cancelled,Finished;
            internal long Size,Written,Ack,Index8;
            internal byte[] Block;
            internal FileStream Store;
            internal string Receiver="",Id=Guid.NewGuid().ToString("N");
            internal void Close(){Cancelled=true;Block=null;if(Store!=null){Store.Dispose();Store=null;}}
            internal string State(){
                return "{\"ok\":true,\"id\":"+MiniJson.Q(Id)+",\"index8\":"+Index8+",\"live\":"+(Live?"true":"false")+",\"accepted\":"+(Accepted?"true":"false")+",\"done\":"+Ack+",\"written\":"+Written+",\"complete\":"+(Finished?"true":"false")+",\"cancel\":"+(Cancelled?"true":"false")+"}";
            }
        }
        private void Dispose4(Line m){if(m!=null&&m.Relay!=null)m.Relay.Close();}
        private string Transfer4(HttpCtx c,Dictionary<string,object>b,Member me,DateTime now){
            if(Field(b,"me")!=me.Id)throw new ArgumentException("聊天身份已改变");
            string action=Field(b,"step"),to=Field(b,"to");
            if(action=="offer"){
                string name=Field(b,"name");
                long size;
                if(!long.TryParse(Field(b,"size"),out size)||size<0||name.Length>900||name.Split('/').Any(n=>n==""||n=="."||n==".."||n.Contains("\\")||n.Contains(":")||n.Any(char.IsControl)))throw new ArgumentException("无效名称或大小");
                string agent=c.Req.Header("User-Agent","");
                long meta8;long.TryParse(Field(b,"index8"),out meta8);
                if(size-Math.Max(0,meta8)>5368709120L&&!agent.Contains("XunDropDesktop30")&&!agent.Contains("XunDrop-V3-ChatBridge")&&!IsHost(c))throw new ArgumentException("网页端单个文件不能超过 5 GiB");
                var peers=clients.Values.Where(x=>x.Id!=me.Id&&(x.Id==to||to=="@ip:"+ChatIp29(c,x))).ToArray();
                if(to!=""&&!peers.Any())throw new ArgumentException("请先与对方建立会话");
                long index8;
                if(!long.TryParse(Field(b,"index8"),out index8))index8=0;
                if(index8<0||index8>size||index8>33554432||(index8>0&&(to==""||name.Contains("/"))))throw new ArgumentException("无效目录清单");
                var f=new Relay4{Size=size,Index8=index8,Live=to!=""};
                if(!f.Live){
                    string tmp=Path.Combine(Path.GetTempPath(),"xundrop-"+Guid.NewGuid().ToString("N"));
                    f.Store=new FileStream(tmp,FileMode.CreateNew,FileAccess.ReadWrite,FileShare.None,65536,FileOptions.DeleteOnClose);
                }
                messages.Enqueue(new Line{Seq=++sequence,From=me.Id,FromIp5=ChatIp29(c,me),To=to,Name=me.Name,Time=now,Body=name,Relay=f});
                while(messages.Count>200)Dispose4(messages.Dequeue());
                return f.State();
            }
            string id=Field(b,"id");
            Line m=messages.FirstOrDefault(x=>x.Relay!=null&&x.Relay.Id==id);
            if(m==null)throw new ArgumentException("邀请已过期或被撤回");
            var r=m.Relay;
            bool owner=m.From==me.Id,recipient=!owner&&(m.To==""||m.To==me.Id||m.To=="@ip:"+ChatIp29(c,me));
            if(!recipient&&!owner)throw new ArgumentException("无权访问");
            if(action=="state"||r.Cancelled)return r.State();
            if(action=="cancel"&&(owner||(recipient&&r.Live&&(r.Receiver==""||r.Receiver==me.Id)))){r.Close();return r.State();}
            if(action=="accept"&&recipient){
                if(r.Live&&r.Receiver!=""&&r.Receiver!=me.Id)throw new ArgumentException("其他窗口正在接收");
                if(r.Live)r.Receiver=me.Id;
                r.Accepted=true;return r.State();
            }
            long pos;
            if(!long.TryParse(Field(b,"pos"),out pos)||pos<0||pos>r.Size)throw new ArgumentException("分片位置错误");
            if(action=="send"&&owner&&pos==r.Written&&(!r.Live||(r.Accepted&&r.Block==null))){
                byte[] data=b["binary28"] as byte[];
                if(data==null||data.Length==0||data.Length>4194304||data.Length>r.Size-pos)throw new ArgumentException("分片大小错误");
                if(r.Live){
                    if(messages.Sum(x=>x.Relay==null||x.Relay.Block==null?0:x.Relay.Block.Length)+data.Length>67108864)throw new ArgumentException("中转繁忙，请稍后再试");
                    r.Block=data;
                }else{r.Store.Position=pos;r.Store.Write(data,0,data.Length);}
                r.Written+=data.Length;
                if(!r.Live){r.Ack=r.Written;r.Finished=r.Written==r.Size;}
                return r.State();
            }
            if(recipient&&r.Accepted&&(!r.Live||r.Receiver==me.Id)){
                if(action=="ack"){
                    if(r.Live){
                        if(pos!=r.Written)throw new ArgumentException("接收位置错误");
                        r.Block=null;r.Ack=pos;r.Finished=pos==r.Size;
                    }
                    return r.State();
                }
                if(action=="get"&&(!r.Live||pos==r.Ack)){
                    if(r.Written<=pos)return r.State();
                    byte[] data=r.Block;
                    if(!r.Live){
                        r.Store.Position=pos;
                        data=new byte[(int)Math.Min(4194304L,r.Written-pos)];
                        int n=0;while(n<data.Length){int count=r.Store.Read(data,n,data.Length-n);if(count==0)throw new IOException("暂存读取失败");n+=count;}
                    }
                    b["result28"]=new Line{Data28=data};return null;
                }
            }
            throw new ArgumentException("传输状态已更改");
        }

        private sealed class Line
		{
			internal long Seq;

			internal string From;

			internal string To;

			internal string Name;

			internal string Body;
            internal byte[] Data28;
            internal string Token28;
            internal Relay4 Relay; internal string FromIp5;

			internal DateTime Time;

			internal string Json()
			{
				return "{\"seq\":" + Seq + ",\"from\":" + MiniJson.Q(From) + ",\"to\":" + MiniJson.Q(To) + ",\"name\":" + MiniJson.Q(Name) + ",\"text\":" + MiniJson.Q(Body) + ",\"time\":" + MiniJson.Q(Time.ToUniversalTime().ToString("o")) + (FromIp5==null?"":",\"fromIP5\":"+MiniJson.Q(FromIp5))+(Relay==null?"":",\"transfer\":"+MiniJson.Q(Relay.Id)+",\"bytes\":"+Relay.Size+",\"index8\":"+Relay.Index8+",\"cancel8\":"+(Relay.Cancelled?"true":"false")+",\"live\":"+(Relay.Live?"true":"false")) + (Data28==null?"":",\"attachment\":"+MiniJson.Q(Token28)+",\"bytes\":"+Data28.Length) + "}";
			}
		}

		private readonly object sync = new object();

		// 网页每秒报告一次在线；超过这个时间没有报告且没有请求在进行，即转入离线
		private const double IdleSeconds = 3.5;

		private readonly Dictionary<string,Visit> history=new Dictionary<string,Visit>();
        private void Remember(Visit v,bool revoke){
            if(revoke){v.Manager=v.Super=false;v.ManagerName=v.ManagerKey="";}
            history[v.Ip]=v;
        }
        private readonly Dictionary<string, Visit> online = new Dictionary<string, Visit>();

		private readonly Dictionary<string, DateTime> cooldown = new Dictionary<string, DateTime>();

		private HashSet<string> denied = new HashSet<string>();

		private int limit;

		private string path;

		internal Func<DateTime> Clock = () => DateTime.UtcNow;

		internal bool ResolveNames;

		private readonly Dictionary<string, Transfer> tasks = new Dictionary<string, Transfer>();

		private readonly Queue<string> records = new Queue<string>();

		private string logPath;

		private int appended;

		private bool logError;

		private readonly Dictionary<string, Member> clients = new Dictionary<string, Member>();

		private readonly Queue<Line> messages = new Queue<Line>();

		private readonly List<long> recalled29 = new List<long>();

		private long sequence;

		internal int Limit
		{
			get
			{
				lock (sync)
				{
					return limit;
				}
			}
		}

		internal int Count
		{
			get
			{
				lock (sync)
				{
					Expire();
					return online.Count;
				}
			}
		}

		internal void Load(string file)
		{
			lock (sync)
			{
				path = file;
				LoadTransfers(file);
				if (!File.Exists(file))
				{
					return;
				}
				Dictionary<string, object> dictionary = MiniJson.Parse(File.ReadAllText(file, Encoding.UTF8)) as Dictionary<string, object>;
				if (dictionary == null)
				{
					throw new InvalidDataException();
				}
				int num = Convert.ToInt32(dictionary["limit"]);
				if (num < 0 || num > 9999)
				{
					throw new InvalidDataException();
				}
				List<object> list = (List<object>)dictionary["blocked"];
				HashSet<string> hashSet = new HashSet<string>();
				foreach (object item in list)
				{
					IPAddress address;
					if (!IPAddress.TryParse(item as string, out address) || IPAddress.IsLoopback(address))
					{
						throw new InvalidDataException();
					}
					hashSet.Add(address.ToString());
				}
				denied = hashSet;
				limit = num;
			}
		}

		private void Persist(int value, HashSet<string> addresses)
		{
			if (path != null)
			{
				Directory.CreateDirectory(Path.GetDirectoryName(path));
				string contents = "{\"limit\":" + value + ",\"blocked\":[" + string.Join(",", addresses.Select(MiniJson.Q).ToArray()) + "]}";
				string sourceFileName = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
				try
				{
					File.WriteAllText(sourceFileName, contents, new UTF8Encoding(false));
					if (File.Exists(path))
					{
						File.Replace(sourceFileName, path, null);
					}
					else
					{
						File.Move(sourceFileName, path);
					}
				}
				finally
				{
					if (File.Exists(sourceFileName))
					{
						File.Delete(sourceFileName);
					}
				}
			}
			limit = value;
			denied = addresses;
		}

		internal void SetLimit(int n)
		{
			lock (sync)
			{
				Expire();
				if (n < 0 || n > 9999)
				{
					throw new ArgumentException("请输入 0 到 9999 的整数");
				}
				if (n > 0 && n < online.Count)
				{
					throw new ArgumentException("当前有 " + online.Count + " 台在线。请先移出多余设备，再降低上限。");
				}
				Persist(n, denied);
			}
		}

		private void Expire()
		{
			DateTime now = Clock();
			string[] array = (from p in online
				where p.Value.Active == 0 && (now - p.Value.Last).TotalSeconds >= IdleSeconds
				select p.Key).ToArray();
			foreach (string key in array)
			{
				Remember(online[key],false);online.Remove(key);
			}
			string[] array2 = (from p in cooldown
				where p.Value <= now
				select p.Key).ToArray();
			foreach (string key2 in array2)
			{
				cooldown.Remove(key2);
			}
		}

		private static void Disconnect(IEnumerable<TcpClient> sockets)
		{
			foreach (TcpClient socket in sockets)
			{
				try
				{
					socket.Close();
				}
				catch
				{
				}
			}
		}

		internal void Stop()
		{
			TcpClient[] sockets;
			lock (sync)
			{
				sockets = online.Values.SelectMany((Visit v) => v.Clients).ToArray();
				foreach(var v in online.Values)Remember(v,true);
                foreach(var v in history.Values){v.Manager=v.Super=false;v.ManagerName=v.ManagerKey="";}
                online.Clear();
				clients.Clear();
                foreach(var item4 in messages)Dispose4(item4);
				messages.Clear();
			}
			Disconnect(sockets);
		}

		internal void Manage(string op, string ip)
		{
			TcpClient[] sockets;
			lock (sync)
			{
				Expire();
				HashSet<string> hashSet = new HashSet<string>(denied);
				if (op == "allow")
				{
					if (!hashSet.Remove(ip))
					{
						throw new ArgumentException("该地址已不在黑名单中");
					}
					Persist(limit, hashSet);
					cooldown.Remove(ip);
					return;
				}
				Visit value;
				if (string.IsNullOrEmpty(ip) || !online.TryGetValue(ip, out value))
				{
					throw new ArgumentException("该访客已离线，请刷新后重试");
				}
				if (op == "block")
				{
					hashSet.Add(ip);
					Persist(limit, hashSet);
				}
				else
				{
					if (!(op == "kick"))
					{
						throw new ArgumentException("未知管理操作");
					}
					cooldown[ip] = Clock().AddSeconds(5.0);
				}
				foreach (Transfer item in tasks.Values.Where((Transfer x) => x.Ip == ip))
				{
					item.State = "cancel";
				}
				sockets = value.Clients.ToArray();
				Remember(value,true);online.Remove(ip);
				LeaveChat(ip);
			}
			Disconnect(sockets);
		}

		private static string Clean(string s, int max)
		{
			if (string.IsNullOrWhiteSpace(s))
			{
				return "";
			}
			s = Regex.Replace(s, "[\\p{C}<>\"\\\\]", "").Trim();
			if (s.Length > max)
			{
				return s.Substring(0, max);
			}
			return s;
		}

		internal static string Describe(string ua, string model, out string kind)
		{
			ua = Clean(ua, 700);
			model = Clean(model, 64);
			kind = "computer";
			if (ua.Contains("iPhone"))
			{
				kind = "phone";
				return "Apple iPhone";
			}
			if (ua.Contains("iPad") || (ua.Contains("Macintosh") && ua.Contains("Mobile/")))
			{
				kind = "tablet";
				return "Apple iPad";
			}
			if (ua.Contains("Android"))
			{
				kind = (ua.Contains("Mobile") ? "phone" : "tablet");
				if (model == "" || model == "K")
				{
					Match match = Regex.Match(ua, "Android [^;)]+;\\s*(?:[a-z]{2}-[A-Z]{2};\\s*)?([^;)]+?)(?: Build/|[;)])");
					model = Clean(match.Groups[1].Value, 64);
				}
				switch (model)
				{
				case "K":
				case "wv":
				case "":
				case "Mobile":
					if (!(kind == "phone"))
					{
						return "Android 平板";
					}
					return "Android 手机";
				default:
				{
					string text = (model.StartsWith("SM-", StringComparison.OrdinalIgnoreCase) ? "Samsung " : (model.StartsWith("Pixel", StringComparison.OrdinalIgnoreCase) ? "Google " : (Regex.IsMatch(model, "^(Redmi|Mi |POCO)", RegexOptions.IgnoreCase) ? "Xiaomi " : "")));
					return text + model + " · Android";
				}
				}
			}
			if (ua.Contains("Windows") || ua.Contains("Microsoft-WebDAV"))
			{
				return "Windows 电脑";
			}
			if (ua.Contains("Macintosh") || ua.Contains("Mac OS X") || ua.Contains("Darwin"))
			{
				return "Apple Mac";
			}
			if (ua.Contains("CrOS"))
			{
				return "ChromeOS 电脑";
			}
			if (ua.Contains("Linux"))
			{
				return "Linux 电脑";
			}
			kind = "other";
			if (ua.IndexOf("dav", StringComparison.OrdinalIgnoreCase) < 0)
			{
				return "未知设备";
			}
			return "WebDAV 客户端";
		}

		private static bool IsHost(HttpCtx c)
		{
			IPAddress address;
			if (IPAddress.TryParse(c.Req.RemoteIp, out address))
			{
				if (!IPAddress.IsLoopback(address))
				{
					return address.ToString() == c.Req.LocalIp;
				}
				return true;
			}
			return false;
		}

		internal static bool IsLocalRequest(HttpCtx c)
		{
			if (IsHost(c) && c.Req.S is SslStream && c.Req.Header("Origin", "") == "https://" + c.Req.Header("Host", ""))
			{
				return c.Req.Header("Sec-Fetch-Site", "same-origin") == "same-origin";
			}
			return false;
		}

		internal static bool Admin(HttpCtx c)
		{
			if (!IsHost(c))
			{
				return false;
			}
			string text = c.Req.Header("Host", "").ToLowerInvariant();
			string localPortStr = c.LocalPortStr;
			if ((c.DomainAuthority == "" || text != c.DomainAuthority) && text != "localhost:" + localPortStr && text != "127.0.0.1:" + localPortStr && text != "[::1]:" + localPortStr && text != c.Req.LocalIp + ":" + localPortStr)
			{
				return false;
			}
			string text2 = c.Req.Header("Origin", "").ToLowerInvariant();
			if (!(text2 == "") && !(text2 == "http://" + text))
			{
				return text2 == "https://" + text;
			}
			return true;
		}

		internal bool Reject(HttpCtx c, int code, string message)
		{
			c.Resp.Code = code;
			Resp resp = c.Resp;
			object status;
			switch (code)
			{
			default:
				status = "Forbidden";
				break;
			case 503:
				status = "Service Unavailable";
				break;
			case 429:
				status = "Too Many Requests";
				break;
			}
			resp.Status = (string)status;
			c.Req.KeepAlive = false;
			c.Resp.Headers.Add(new KeyValuePair<string, string>("Cache-Control", "no-store"));
			if (code == 429)
			{
				c.Resp.Headers.Add(new KeyValuePair<string, string>("Retry-After", "15"));
			}
			bool flag = c.Req.Path.StartsWith("/api/");
			c.Resp.Headers.Add(new KeyValuePair<string, string>("Content-Type", flag ? "application/json; charset=utf-8" : "text/plain; charset=utf-8"));
			c.Resp.Body = Encoding.UTF8.GetBytes(flag ? ("{\"ok\":false,\"error\":" + MiniJson.Q(message) + "}") : message);
			return false;
		}

		internal bool Allowed(HttpCtx c)
		{
			if (IsHost(c))
			{
				return true;
			}
			lock (sync)
			{
				string remoteIp = c.Req.RemoteIp;
				if (denied.Contains(remoteIp))
				{
					return Reject(c, 403, "此设备已被加入共享黑名单，请联系共享主机。");
				}
				DateTime value;
				if (cooldown.TryGetValue(remoteIp, out value) && value > Clock())
				{
					return Reject(c, 403, "共享主机已将此设备移出，5 秒后可重新访问。");
				}
				return true;
			}
		}

		internal bool Enter(HttpCtx c)
		{
			if (IsHost(c))
			{
				return true;
			}
			IPAddress address;
			if (!IPAddress.TryParse(c.Req.RemoteIp, out address))
			{
				return Reject(c, 403, "无法识别访问地址");
			}
			string ip = address.ToString();
			lock (sync)
			{
				if (!Allowed(c))
				{
					return false;
				}
				Expire();
				Visit v;
				if (!online.TryGetValue(ip, out v))
				{
					if (limit > 0 && online.Count >= limit)
					{
						return Reject(c, 429, "当前在线设备已达上限，请稍后重试。");
					}
					v = new Visit
					{
						Ip = ip
					};
					Visit old;
                    if(history.TryGetValue(ip,out old)){
                        bool same=old.ManagerKey!=""?old.ManagerKey==DeviceKey(c):!(c.Req.S is SslStream)&&old.Browser.Length==32&&old.Browser==c.Req.Header("X-QS-Browser","");
                        if(old.Manager && same){
                            v.Manager=true;v.Super=old.Super;v.ManagerName=old.ManagerName;
                            v.ManagerKey=old.ManagerKey;v.Browser=old.Browser;v.ManagerLast=Clock();
                        }
                        history.Remove(ip);
                    }
                    online[ip] = v;
					if (ResolveNames)
					{
						ThreadPool.QueueUserWorkItem(delegate
						{
							try
							{
								string text2 = Clean(Dns.GetHostEntry(address).HostName, 80);
								lock (sync)
								{
									if (text2 != ip)
									{
										v.Name = text2;
									}
								}
							}
							catch
							{
							}
						});
					}
				}
				string text = Clean(c.Req.Header("Sec-CH-UA-Model", ""), 64);
				if (text != "" && text != "K")
				{
					v.Hint = text;
				}
				string kind;
				string device = Describe(c.Req.Header("User-Agent", ""), v.Hint, out kind);
				if (v.Device == "" || kind != "other")
				{
					v.Device = device;
					v.Kind = kind;
				}
				v.Last = Clock();
				v.Active++;
				if (v.Manager && v.ManagerKey != "" && v.ManagerKey == DeviceKey(c))
				{
					v.ManagerLast = v.Last;
				}
				if (c.Connection != null)
				{
					v.Clients.Add(c.Connection);
				}
				c.EndVisit = delegate
				{
					lock (sync)
					{
						v.Last = Clock();
						v.Active--;
						if (c.Connection != null)
						{
							v.Clients.Remove(c.Connection);
						}
					}
				};
				return true;
			}
		}

		private bool MemberAdmin(HttpCtx c)
		{
			string text = c.Req.Header("X-QS-Browser", "");
			lock (sync)
			{
				Expire();
				Visit value;
				if (!online.TryGetValue(c.Req.RemoteIp, out value) || !value.Manager)
				{
					return false;
				}
				if (value.ManagerKey != "")
				{
					return value.ManagerKey == DeviceKey(c);
				}
				return !(c.Req.S is SslStream) && text.Length == 32 && value.Browser == text;
			}
		}

		internal bool CanReadProtected(HttpCtx c)
		{
			if (!Admin(c))
			{
				if (c.Req.S is SslStream)
				{
					return MemberAdmin(c);
				}
				return false;
			}
			return true;
		}

		internal string Snapshot(HttpCtx c, string model)
		{
			bool flag = Admin(c);
			bool flag2 = flag || MemberAdmin(c);
			string hostDk29 = "host";
            string hostName29 = CleanDisplayName29(c.Cfg == null ? "" : c.Cfg.Name);
			if (hostName29 == "") hostName29 = "共享主机";
			lock (sync)
			{
				Expire();
				Visit value;
				if (online.TryGetValue(c.Req.RemoteIp, out value) && !string.IsNullOrWhiteSpace(model))
				{
					value.Hint = Clean(model, 64);
					value.Device = Describe(c.Req.Header("User-Agent", ""), value.Hint, out value.Kind);
				}
				string text = c.Req.Header("X-QS-Browser", "");
				if (value != null && value.Browser == "" && text.Length == 32)
				{
					value.Browser = text;
				}
				string browserDk29 = "";
				if (System.Text.RegularExpressions.Regex.IsMatch(text ?? "", "^[a-f0-9]{32}$"))
				{
					using (SHA256 sha = SHA256.Create())
						browserDk29 = "chat:" + BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(text))).Replace("-", "");
				}
				List<string> list = new List<string>();
				
				{
					list.Add("{\"kind\":\"computer\",\"self\":" + (IsHost(c) ? "true" : "false") + ",\"managerName\":\"\",\"super\":false,\"manager\":false,\"eligible\":false,\"sending\":false,\"ip\":\"\",\"name\":" + MiniJson.Q(hostName29) + ",\"device\":\"Windows · 共享主机\",\"hasName\":true,\"host\":true,\"canRenameSelf\":" + (IsHost(c) ? "true" : "false") + ",\"dk\":" + MiniJson.Q(hostDk29) + "}");
				}
				int num = 0;
				foreach (Visit v in online.Values.OrderBy((Visit x) => x.Ip))
				{
					num++;
					string visitorDk29 = v.Browser == text ? browserDk29 : ChatDeviceForBrowser29(v.Browser);
					bool isSelfVisit29 = v.Ip == c.Req.RemoteIp;
					string text2 = "{\"kind\":" + MiniJson.Q(v.Kind) + ",\"self\":" + (isSelfVisit29 ? "true" : "false") + ",\"dk\":" + MiniJson.Q(visitorDk29);
					if (flag2)
					{
						text2 = text2 + ",\"managerName\":" + MiniJson.Q(v.ManagerName);
						text2 += ",\"super\":"+(v.Super?"true":"false")+",\"manager\":" + (v.Manager ? "true" : "false") + ",\"eligible\":" + ((v.Browser != "") ? "true" : "false");
						text2 += ",\"sending\":" + (tasks.Values.Any((Transfer t) => t.Ip == v.Ip && t.Up && !t.LocalPause && t.State == "run" && (Clock() - t.Seen).TotalSeconds < 10.0) ? "true" : "false");
						string discovered = c.Ui != null ? Clean(c.Ui.KnownPeerName(v.Ip), 80) : "";
						string fallback = discovered != "" ? discovered : (v.Name != "" ? v.Name : "访客 " + num);
						string nick29 = MapValue29(c.Cfg.PeerNicks29, visitorDk29, "ip:" + v.Ip);
						string remark29 = MapValue29(c.Cfg.PeerRemarks29, visitorDk29, "ip:" + v.Ip);
						string display29 = DisplayName29(c.Cfg, v.Ip, visitorDk29, fallback);
						bool canRenamePeer29 = flag2 && !v.Manager && !v.Super && v.Browser != "";
						text2 += ",\"ip\":" + MiniJson.Q(v.Ip) + ",\"name\":" + MiniJson.Q(display29) + ",\"device\":" + MiniJson.Q(v.Device) + ",\"nick\":" + MiniJson.Q(nick29) + ",\"remark\":" + MiniJson.Q(remark29) + ",\"canRename\":" + (canRenamePeer29 ? "true" : "false") + ",\"canRenameSelf\":" + (isSelfVisit29 ? "true" : "false") + ",\"hasName\":" + ((discovered == "" && v.Name == "" && remark29 == "" && nick29 == "") ? "false" : "true");
					}
					else if (isSelfVisit29)
					{
						string selfName29 = DisplayName29(c.Cfg, v.Ip, visitorDk29, v.Name != "" ? v.Name : "我");
						text2 += ",\"ip\":" + MiniJson.Q(v.Ip) + ",\"name\":" + MiniJson.Q(selfName29) + ",\"canRenameSelf\":true";
					}
					list.Add(text2 + "}");
				}
				var offline=new List<string>();
                if(flag2)foreach(var prev in history.Values.OrderByDescending(p=>p.Last)){
                    string prevDk29=ChatDeviceForBrowser29(prev.Browser);
                    string prevName29=DisplayName29(c.Cfg,prev.Ip,prevDk29,prev.Name==""?prev.Ip:prev.Name);
                    offline.Add("{\"ip\":"+MiniJson.Q(prev.Ip)+",\"dk\":"+MiniJson.Q(prevDk29)+",\"name\":"+MiniJson.Q(prevName29)+",\"kind\":"+MiniJson.Q(prev.Kind)+",\"device\":"+MiniJson.Q(prev.Device)+",\"last\":"+MiniJson.Q(prev.Last.ToUniversalTime().ToString("o"))+",\"manager\":"+(prev.Manager?"true":"false")+",\"super\":"+(prev.Super?"true":"false")+",\"canRename\":"+(flag2&&!prev.Manager&&!prev.Super?"true":"false")+",\"managerName\":"+MiniJson.Q(prev.ManagerName)+"}");
                }
                return "{\"ok\":true,\"offline\":["+string.Join(",",offline.ToArray())+"],\"super\":"+(SuperAdmin(c)?"true":"false")+",\"owner\":" + (flag ? "true" : "false") + ",\"admin\":" + (flag2 ? "true" : "false") + ",\"limit\":" + limit + ",\"people\":[" + string.Join(",", list.ToArray()) + "],\"blocked\":[" + (flag2 ? string.Join(",", denied.OrderBy((string x) => x).Select(MiniJson.Q).ToArray()) : "") + "]}";
			}
		}

		private static string Field(Dictionary<string, object> d, string k)
		{
			object value;
			if (!d.TryGetValue(k, out value))
			{
				return "";
			}
			return Convert.ToString(value) ?? "";
		}

		private static string Browser(HttpCtx c)
  {
   string device=DeviceKey(c);if(device!="")return device.Substring(7);
			string text = c.Req.Header("X-QS-Browser", "");
			if (!Regex.IsMatch(text, "^[a-f0-9]{32}$"))
			{
				throw new ArgumentException("请刷新传输页面");
			}
			return BrowserHash29(text);
		}

		private static string BrowserHash29(string text)
		{
			using (SHA256 sHA = SHA256.Create())
			{
				return BitConverter.ToString(sHA.ComputeHash(Encoding.UTF8.GetBytes(text))).Replace("-", "");
			}
		}

		private static string ChatDeviceForBrowser29(string raw)
		{
			return Regex.IsMatch(raw ?? "", "^[a-f0-9]{32}$") ? "chat:" + BrowserHash29(raw) : "";
		}

		private static bool ChatLoopIp29(string ip)
		{
			return ip == "127.0.0.1" || ip == "::1" || (ip ?? "").StartsWith("::ffff:127.");
		}

		// 主机自己的网页端/客户端可能分别以 127.0.0.1 和局域网 IP 建立聊天会话，
		// 统一归一到当前请求到达的局域网地址（或本机首张私网网卡地址），用于按设备合并。
		private static string ChatLanIp29()
		{
			try
			{
				foreach (System.Net.NetworkInformation.NetworkInterface ni in System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces())
				{
					if (ni.OperationalStatus != System.Net.NetworkInformation.OperationalStatus.Up) continue;
					if (ni.NetworkInterfaceType != System.Net.NetworkInformation.NetworkInterfaceType.Ethernet &&
						ni.NetworkInterfaceType != System.Net.NetworkInformation.NetworkInterfaceType.Wireless80211) continue;
					foreach (System.Net.NetworkInformation.UnicastIPAddressInformation ua in ni.GetIPProperties().UnicastAddresses)
					{
						if (ua.Address.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork) continue;
						byte[] b = ua.Address.GetAddressBytes();
						bool priv = b[0] == 10 || (b[0] == 172 && b[1] >= 16 && b[1] <= 31) || (b[0] == 192 && b[1] == 168);
						if (priv) return ua.Address.ToString();
					}
				}
			}
			catch { }
			return "";
		}

		private static string ChatIp29(HttpCtx c, Member x)
		{
			string ip = x == null ? "" : (x.Ip ?? "");
			if (ChatLoopIp29(ip))
			{
				string via = c == null ? "" : (c.Req.LocalIp ?? "");
				IPAddress viaAddr;
				if (!ChatLoopIp29(via) && IPAddress.TryParse(via, out viaAddr)) return via;
				if (x != null && x.Host)
				{
					string lan = ChatLanIp29();
					if (lan != "") return lan;
				}
			}
			return ip;
		}

		internal static string CleanDisplayName29(string value)
		{
			value = Clean(value ?? "", 24).Trim();
			return value.Length == 0 ? "" : value;
		}

		private static string MapValue29(Dictionary<string, string> map, params string[] keys)
		{
			if (map == null || keys == null) return "";
			foreach (string key in keys)
			{
				string value;
				if (!string.IsNullOrWhiteSpace(key) && map.TryGetValue(key, out value) && !string.IsNullOrWhiteSpace(value))
					return value.Trim();
			}
			return "";
		}

		internal static string DisplayName29(Config cfg, string ip, string stableKey, string fallback)
		{
			// 同一 IP 的网页端/客户端已按一台设备合并，IP 级名称优先于历史浏览器指纹键，
			// 避免访客改名后旧的设备键备注一直覆盖新名字。
			string remark = MapValue29(cfg == null ? null : cfg.PeerRemarks29, "ip:" + ip, ip, stableKey);
			if (remark != "") return remark;
			string nick = MapValue29(cfg == null ? null : cfg.PeerNicks29, "ip:" + ip, ip, stableKey);
			if (nick != "") return nick;
			return string.IsNullOrWhiteSpace(fallback) ? "" : fallback.Trim();
		}

		private static void RememberNameKey29(Dictionary<string, string> map, string key, string ip, string name)
		{
			if (map == null) return;
			if (!string.IsNullOrWhiteSpace(key)) map[key] = name;
			if (!string.IsNullOrWhiteSpace(ip))
			{
				map["ip:" + ip] = name;
				map[ip] = name;
			}
		}

		private static void RemoveNameKey29(Dictionary<string, string> map, string key, string ip)
		{
			if (map == null) return;
			if (!string.IsNullOrWhiteSpace(key)) map.Remove(key);
			if (!string.IsNullOrWhiteSpace(ip))
			{
				map.Remove("ip:" + ip);
				map.Remove(ip);
			}
		}

		private void LoadTransfers(string file)
		{
			logPath = Path.Combine(Path.GetDirectoryName(file), "transfer-log.jsonl");
			try
			{
				if (!File.Exists(logPath))
				{
					return;
				}
				foreach (string item in File.ReadLines(logPath))
				{
					if (item.Length < 68 || item[64] != '\t')
					{
						continue;
					}
					try
					{
						if (!(MiniJson.Parse(item.Substring(65)) is Dictionary<string, object>))
						{
							continue;
						}
					}
					catch
					{
						continue;
					}
					records.Enqueue(item);
					if (records.Count > 5000)
					{
						records.Dequeue();
					}
				}
			}
			catch
			{
				logError = true;
			}
		}

		private static string Text(string s)
		{
			return MiniJson.Q(s ?? "");
		}

		internal void Deleted(HttpCtx c, string full, bool folder, bool permanent = false)
		{
			Change(c, (folder ? "已删除文件夹" : "已删除文件") + (permanent ? " · 永久删除" : " · 主机回收站"), full);
		}

		private static string DisplayPath(HttpCtx c, string full)
		{
			foreach (KeyValuePair<string, string> item in Dav.RootMap(c.Cfg))
			{
				string text = Path.GetFullPath(item.Value).TrimEnd('\\') + "\\";
				if (full.StartsWith(text, StringComparison.OrdinalIgnoreCase))
				{
					return item.Key + "/" + full.Substring(text.Length).Replace('\\', '/');
				}
			}
			return Path.GetFileName(full);
		}

		internal void Change(HttpCtx c, string action, string full, string target = null)
		{
			string text = c.Req.RemoteIp ?? "";
			string text2 = DisplayPath(c, full);
			if (target != null)
			{
				text2 = text2 + " → " + DisplayPath(c, target);
			}
			lock (sync)
			{
				Visit value;
				online.TryGetValue(text, out value);
				string changeDk29 = value != null ? ChatDeviceForBrowser29(value.Browser) : "";
				string discoveredChange29 = c.Ui != null ? Clean(c.Ui.KnownPeerName(text), 80) : "";
				string changeFallback29 = Admin(c) ? CleanDisplayName29(c.Cfg.Name) : (discoveredChange29 != "" ? discoveredChange29 : ((value == null) ? "访客" : ((value.Name != "") ? value.Name : value.Device)));
				string device = DisplayName29(c.Cfg, text, changeDk29, changeFallback29 == "" ? "共享主机" : changeFallback29);
				Record(new Transfer
				{
					Key = new string('0', 64),
					Ip = text,
					Device = device,
					Dest = text2,
					Up = false
				}, action, Path.GetFileName(target ?? full), 0L);
			}
		}

		private void Record(Transfer t, string state, string name, long bytes)
		{
			string text = t.Key + "\t{\"change\":" + ((t.Key == new string('0', 64)) ? "true" : "false") + ",\"time\":" + Text(Clock().ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss")) + ",\"device\":" + Text(t.Device) + ",\"ip\":" + Text(t.Ip) + ",\"up\":" + (t.Up ? "true" : "false") + ",\"title\":" + Text(name) + ",\"dest\":" + Text(t.Dest) + ",\"bytes\":" + bytes + ",\"state\":" + Text(state) + "}";
			records.Enqueue(text);
			if (records.Count > 5000)
			{
				records.Dequeue();
			}
			if (logPath == null)
			{
				return;
			}
			try
			{
				Directory.CreateDirectory(Path.GetDirectoryName(logPath));
				if (records.Count == 5000 && ++appended >= 500)
				{
					File.WriteAllLines(logPath + ".tmp", records.ToArray(), Encoding.UTF8);
					File.Replace(logPath + ".tmp", logPath, null);
					appended = 0;
				}
				else
				{
					File.AppendAllText(logPath, text + Environment.NewLine, Encoding.UTF8);
				}
			}
			catch
			{
				logError = true;
			}
		}

		private void Prune()
		{
			Transfer[] array = tasks.Values.Where((Transfer x) => (Clock() - x.Seen).TotalMinutes > 3.0).ToArray();
			foreach (Transfer transfer in array)
			{
				Record(transfer, (transfer.State == "cancel") ? "已取消" : "连接中断", transfer.Title, transfer.Done);
				tasks.Remove(transfer.Id);
			}
		}

        internal Action<long,long,int,int> DesktopReporter(HttpCtx c,string id)
        {
            string browser=Browser(c);
            return delegate(long done,long total,int passed,int count) {
            for(;;)
            {
                lock(sync)
                {
                    Transfer t;
                    if(!tasks.TryGetValue(id,out t))throw new IOException("保存任务已过期，请重试");
                    if(NormalizePeerIp30(t.Ip)!=NormalizePeerIp30(c.Req.RemoteIp)||t.Up||t.Key!=browser)throw new IOException("保存任务与当前设备不匹配");
                    if(t.State=="cancel")throw new IOException("保存已取消");
                    if(!t.LocalPause && t.State!="pause")t.Seen=Clock();
                    t.Native=true;t.Done=done;t.Total=total;t.Passed=passed;t.Count=count;
                    if(!t.LocalPause && t.State!="pause")return;
                }
                Thread.Sleep(150);
            }
            };
        }

		internal string UploadState(HttpCtx c, string id, string name, long bytes, bool complete)
		{
			if (string.IsNullOrEmpty(id))
			{
				return "run";
			}
			lock (sync)
			{
				Transfer value;
				if (!tasks.TryGetValue(id, out value) || !value.Up || value.Key != Browser(c) || value.Ip != c.Req.RemoteIp)
				{
					return "cancel";
				}
				value.Seen = Clock();
				value.Current = name;
				if (complete)
				{
					value.Saved += bytes;
					value.Done = Math.Max(value.Done, value.Saved);
					Record(value, "上传完成", name, bytes);
				}
				return value.State;
			}
		}

		private static long Amount(Dictionary<string, object> d, string k)
		{
			long result;
			if (!long.TryParse(Field(d, k), out result))
			{
				return 0L;
			}
			return Math.Max(0L, result);
		}

		private string Transfers(HttpCtx c, Dictionary<string, object> b, string op)
		{
			string key = Browser(c);
			string remoteIp = c.Req.RemoteIp;
			string key2 = Field(b, "id");
			bool flag = Admin(c);
			lock (sync)
			{
				Prune();
				bool manage = flag || MemberAdmin(c);
				switch (op)
				{
				case "txLog":
				{
					int num = (int)Math.Min(99L, Amount(b, "page"));
					List<string> list2 = (from line in records.Reverse()
						where manage || (line.StartsWith(key + "\t", StringComparison.Ordinal) && line.Substring(65).Contains("\"up\":true,"))
						select line).Skip(num * 50).Take(51).ToList();
					IEnumerable<string> logRows29 = list2.Take(50).Select(x =>
					{
						string json = x.Substring(65);
						try
						{
							Dictionary<string, object> row = MiniJson.Parse(json) as Dictionary<string, object>;
							if (row == null) return json;
							object ipObj29, nameObj29;
							string ipLog = row.TryGetValue("ip", out ipObj29) ? Convert.ToString(ipObj29) : "";
							string oldName = row.TryGetValue("device", out nameObj29) ? Convert.ToString(nameObj29) : "";
							string newName = DisplayName29(c.Cfg, ipLog, "", oldName);
							return System.Text.RegularExpressions.Regex.Replace(json, "\"device\":\".*?\",\"ip\":", "\"device\":" + MiniJson.Q(newName) + ",\"ip\":", System.Text.RegularExpressions.RegexOptions.Singleline);
						}
						catch { return json; }
					});
					return "{\"ok\":true,\"more\":" + ((list2.Count > 50) ? "true" : "false") + ",\"errorDisk\":" + (logError ? "true" : "false") + ",\"rows\":[" + string.Join(",", logRows29.ToArray()) + "]}";
				}
				case "txList":
				{
					if (!manage)
					{
						throw new ArgumentException("需要成员管理权限");
					}
					List<string> list = new List<string>();
					foreach (Transfer value3 in tasks.Values)
					{
						if (!(value3.Key == key) && !(value3.State == "cancel"))
						{
							string rowDevice29 = DisplayName29(c.Cfg, value3.Ip, value3.Key, value3.Device);
							list.Add("{\"id\":" + Text(value3.Id) + ",\"device\":" + Text(rowDevice29) + ",\"ip\":" + Text(value3.Ip) + ",\"title\":" + Text(value3.Title) + ",\"dest\":" + Text(value3.Dest) + ",\"current\":" + Text(value3.Current) + ",\"up\":" + (value3.Up ? "true" : "false") + ",\"folder\":" + (value3.Folder ? "true" : "false") + ",\"state\":" + Text(value3.State) + ",\"local\":" + (value3.LocalPause ? "true" : "false") + ",\"done\":" + value3.Done + ",\"total\":" + value3.Total + ",\"speed\":" + value3.Speed + "}");
						}
					}
					return "{\"ok\":true,\"rows\":[" + string.Join(",", list.ToArray()) + "]}";
				}
				case "txStart":
				{
					if (tasks.Count >= 500)
					{
						throw new ArgumentException("任务过多");
					}
					Visit value2;
					online.TryGetValue(remoteIp, out value2);
					string discoveredDevice29 = !flag && c.Ui != null ? Clean(c.Ui.KnownPeerName(remoteIp), 80) : "";
					string fallbackDevice29 = flag ? CleanDisplayName29(c.Cfg.Name) : (discoveredDevice29 != "" ? discoveredDevice29 : ((value2 == null) ? "访客" : ((value2.Name != "") ? value2.Name : value2.Device)));
					if (fallbackDevice29 == "") fallbackDevice29 = flag ? "共享主机" : "访客";
					string visitDk29 = value2 != null ? ChatDeviceForBrowser29(value2.Browser) : "";
					string device = DisplayName29(c.Cfg, remoteIp, visitDk29, fallbackDevice29);
					Transfer transfer = new Transfer();
					transfer.Id = Guid.NewGuid().ToString("N");
					transfer.Key = key;
					transfer.Ip = remoteIp;
					transfer.Device = device;
					transfer.Up = Field(b, "up") == "1";
					transfer.Folder = Field(b, "folder") == "1";
					transfer.Title = Field(b, "title");
					transfer.Dest = Field(b, "dest");
					transfer.Total = Amount(b, "total");
					transfer.Seen = Clock();
					Transfer value = transfer;
					tasks[value.Id] = value;
					return "{\"ok\":true,\"id\":" + Text(value.Id) + "}";
				}
				default:
				{
					Transfer value;
					if (!tasks.TryGetValue(key2, out value))
					{
						throw new ArgumentException("任务已结束");
					}
					if (op == "txControl")
					{
						string text = Field(b, "cmd");
						if (!manage || value.Key == key || value.State == "cancel" || (text != "pause" && text != "run" && text != "cancel"))
						{
							throw new ArgumentException("不能管理此任务");
						}
						value.State = text;
					}
					else
					{
						if (value.Ip != remoteIp || value.Key != key)
						{
							throw new ArgumentException("任务不属于此设备");
						}
						value.Seen = Clock();
						value.LocalPause = Field(b, "paused") == "1";
						value.Speed = Amount(b, "speed");
						if(!value.Native)value.Total = Amount(b, "total");
						value.Done = Math.Max(value.Done, Amount(b, "done"));
						if (op == "txEnd")
						{
							string text2 = Field(b, "result");
							if (!value.Up || value.Folder || text2 != "ok")
							{
								Record(value, (value.State == "cancel" || text2 == "stop") ? "已取消" : ((!(text2 == "ok")) ? "失败" : (value.Up ? "文件夹完成" : "下载完成")), value.Title, value.Done);
							}
							tasks.Remove(key2);
						}
						else if (op != "txPoll")
						{
							throw new ArgumentException("操作无效");
						}
					}
					return "{\"ok\":true,\"state\":" + Text(value.State) + (value.Native?",\"desktop\":true,\"done\":"+value.Done+",\"total\":"+value.Total+",\"passed\":"+value.Passed+",\"count\":"+value.Count:"") + "}";
				}
				}
			}
		}

		internal void Handle(HttpCtx c, Dictionary<string, object> body)
		{
			if (c.Req.Method != "POST" || c.Req.Header("X-QuickShare", "") != "1")
			{
				Reject(c, 403, "无权访问");
				return;
			}
			object value;
			string text = (body.TryGetValue("op", out value) ? (value as string) : "");
			string model = (body.TryGetValue("model", out value) ? (value as string) : "");
			string ip = (body.TryGetValue("ip", out value) ? (value as string) : "");
			bool flag = Admin(c);
			if (text != null && text.StartsWith("tx", StringComparison.Ordinal))
			{
				c.Resp.Headers.Add(new KeyValuePair<string, string>("Content-Type", "application/json; charset=utf-8"));
				c.Resp.Headers.Add(new KeyValuePair<string, string>("Cache-Control", "no-store"));
				try
				{
					c.Resp.Body = Encoding.UTF8.GetBytes(Transfers(c, body, text));
					return;
				}
				catch (ArgumentException ex)
				{
					c.Resp.Body = Encoding.UTF8.GetBytes("{\"ok\":false,\"error\":" + MiniJson.Q(ex.Message) + "}");
					return;
				}
			}
			if (text=="chat4" || text=="chatRead28" || text == "chat" || text == "renameSelf29" || text == "renamePeer29" || text == "recall29" || (text == "list" && Field(body, "chat") == "yes"))
			{
                c.Resp.Headers.Add(new KeyValuePair<string,string>("Cache-Control","no-store"));
				try
				{
					string text2 = Chat(c, body, text == "chat");
                    if(text2==null){
                        Line attachment=(Line)body["result28"];
                        if(Field(body,"dst")==""){
                            c.Resp.Headers.Add(new KeyValuePair<string,string>("Content-Type","application/octet-stream"));
                            c.Resp.Headers.Add(new KeyValuePair<string,string>("X-Content-Type-Options","nosniff"));
                            c.Resp.Body=attachment.Data28;
                            return;
                        }
                        text2=FileActions.SaveAttachment28(c,Field(body,"dst"),attachment.Body,attachment.Data28);
                        c.Resp.Headers.Add(new KeyValuePair<string,string>("Content-Type","application/json; charset=utf-8"));
                        c.Resp.Body=Encoding.UTF8.GetBytes(text2);
                        return;
                    }
                    c.Resp.Headers.Add(new KeyValuePair<string,string>("Content-Type","application/json; charset=utf-8"));
					if(text=="chat4"){c.Resp.Body=Encoding.UTF8.GetBytes(text2);return;}
                    string text3 = ((text == "chat") ? "{\"ok\":true" : Snapshot(c, model).TrimEnd('}'));
					c.Resp.Body = Encoding.UTF8.GetBytes(text3 + ",\"chat\":" + text2 + "}");
					return;
				}
				catch (Exception ex2)
				{
                    c.Resp.Headers.Add(new KeyValuePair<string,string>("Content-Type","application/json; charset=utf-8"));
					c.Resp.Body = Encoding.UTF8.GetBytes("{\"ok\":false,\"error\":" + MiniJson.Q(ex2 is ArgumentException||ex2 is IOException?ex2.Message:"附件处理失败") + "}");
					return;
				}
			}
			bool delegateRole=SuperAdmin(c)&&(text=="grant"||text=="revoke");
 if (text != "list" && !flag && !delegateRole && (!MemberAdmin(c) || (text != "kick" && text != "block" && text != "allow")))
			{
				Reject(c, 403, "无权执行该操作");
				return;
			}
			c.Resp.Headers.Add(new KeyValuePair<string, string>("Cache-Control", "no-store"));
			c.Resp.Headers.Add(new KeyValuePair<string, string>("Content-Type", "application/json; charset=utf-8"));
			try
			{
				if (text != "list")
				{
					lock (sync)
					{
						Expire();
						Visit value2;
						if(!online.TryGetValue(ip ?? "",out value2)&&text=="revoke")history.TryGetValue(ip??"",out value2);
						if (!flag && (!MemberAdmin(c) || ip == c.Req.RemoteIp || (value2 != null && value2.Manager && (!delegateRole||value2.Super))))
						{
							Reject(c, 403, "仅主机可管理管理员");
							return;
						}
						bool promote=flag&&text=="super";
 if(promote)text="grant";
 if ((flag||delegateRole) && (text == "grant" || text == "revoke"))
						{
							if (value2 == null || (text=="grant" && value2.Browser == ""))
							{
								throw new ArgumentException("请让访客打开新版网页并刷新");
							}
							if (text == "grant" && (c.Req.S is SslStream||clients.Values.Any(m=>m.Ip==ip&&m.Device!="")))
							{
								string peer = Field(body, "peer");
								Member[] array = clients.Values.Where((Member m) => !m.Host && m.Ip == ip && !string.IsNullOrEmpty(m.Device) && (Clock() - m.Seen).TotalSeconds < IdleSeconds && (peer == "" || m.Id == peer)).ToArray();
								if (array.Length != 1)
								{
									throw new ArgumentException("请选择具体的在线浏览器，或刷新设备列表");
								}
								value2.ManagerKey = array[0].Device;
								value2.ManagerName = array[0].Name;
								value2.ManagerLast = Clock();
							}
							else
							{
								value2.ManagerKey = (value2.ManagerName = "");
							}
							value2.Super=promote;value2.Manager = text == "grant";
						}
						else
						{
							Manage(text, ip ?? "");
						}
					}
				}
				c.Resp.Body = Encoding.UTF8.GetBytes(Snapshot(c, model));
			}
			catch (Exception ex3)
			{
				string s = ((ex3 is ArgumentException) ? ex3.Message : "无法保存访客设置，请检查配置目录的写入权限");
				c.Resp.Body = Encoding.UTF8.GetBytes("{\"ok\":false,\"error\":" + MiniJson.Q(s) + "}");
			}
		}

		private void LeaveChat(string ip)
		{
			string[] array = (from x in clients
				where x.Value.Ip == ip
				select x.Key).ToArray();
			foreach (string key in array)
			{
				clients.Remove(key);
			}
		}

		private static string ChatCookie(HttpCtx c)
		{
			string[] array = c.Req.Header("Cookie", "").Split(';');
			foreach (string text in array)
			{
				string[] array2 = text.Trim().Split('=');
				if (array2.Length == 2 && array2[0] == "QSChat")
				{
					return array2[1];
				}
			}
			return "";
		}

		private string Chat(HttpCtx c, Dictionary<string, object> b, bool sending)
		{
			string text = FileActions.AccountName(c);
			string text2;
			try { text2 = "chat:" + Browser(c); }
			catch { text2 = DeviceKey(c, true); }
			lock (sync)
			{
				DateTime now = Clock();
				string[] array = (from x in clients
					where (now - x.Value.Seen).TotalMinutes >= 30.0 && !messages.Any(m=>m.From==x.Value.Id||m.To==x.Value.Id||m.To=="@ip:"+ChatIp29(c,x.Value))
					select x.Key).ToArray();
				foreach (string key in array)
				{
					clients.Remove(key);
				}
				string key2 = ChatCookie(c);
				string remoteIp = c.Req.RemoteIp;
				Member me;
				if(text2!="")key2=clients.Where(x=>x.Value.Device==text2&&x.Value.Ip==remoteIp&&x.Value.Account==text&&x.Value.Host==Admin(c)).Select(x=>x.Key).FirstOrDefault()??"";
 if (!clients.TryGetValue(key2, out me) || me.Ip != remoteIp || me.Account != text || me.Device != text2)
				{
					if (sending)
					{
						throw new ArgumentException("聊天身份已更新，请刷新后重试");
					}
					if (me != null && me.Ip == remoteIp)
					{
						clients.Remove(key2);
					}
					if (clients.Count >= 2048)
					{
						throw new ArgumentException("聊天人数已满");
					}
					key2 = Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N");
					string kind = "computer";
					bool flag = Admin(c);
					me = new Member
					{
						Ip = remoteIp,
						Host = flag,
						Account = text
					};
					string text3 = (flag ? "共享主机" : ((text != "") ? ("账号 " + text) : Describe(c.Req.Header("User-Agent", ""), Field(b, "model"), out kind)));
					me.Kind = kind;
					me.Device = text2;
					string shortKey=(text2=="")?me.Id.Substring(0,5):text2.Substring(Math.Max(0,text2.Length-5));
					me.Name = text3 + " · " + shortKey;
					clients.Add(key2, me);
					c.Resp.Headers.Add(new KeyValuePair<string, string>("Set-Cookie", "QSChat=" + key2 + "; Path=/; HttpOnly; SameSite=Strict" + ((c.Req.S is SslStream) ? "; Secure" : "")));
				}
				me.Seen = now;
				string renameOp29 = Field(b, "op");
				string reportedNick29 = CleanDisplayName29(Field(b, "nick"));
				if (reportedNick29 != "" && renameOp29 != "renameSelf29" && !(me.Host && IsHost(c)))
				{
					RememberNameKey29(c.Cfg.PeerNicks29, me.Device, remoteIp, reportedNick29);
					Visit nickVisit29;
					if (online.TryGetValue(remoteIp, out nickVisit29)) nickVisit29.Name = reportedNick29;
				}
				if (renameOp29 == "renameSelf29")
				{
					string selfName29 = CleanDisplayName29(Field(b, "name"));
					if (selfName29 == "") throw new ArgumentException("请输入 1 至 24 字的名字");
					if (me.Host && IsHost(c))
					{
						c.Cfg.Name = selfName29;
						c.Cfg.Save();
						if (c.Ui != null) c.Ui.InvokeIfRequired(delegate { c.Ui.RefreshState(); });
					}
					else
					{
						// 访客自己改名后同步到主机所有按 IP/设备读取名称的界面；
						// 与管理员备注共用同一显示名，后修改者生效。
						RememberNameKey29(c.Cfg.PeerNicks29, me.Device, remoteIp, selfName29);
						RememberNameKey29(c.Cfg.PeerRemarks29, me.Device, remoteIp, selfName29);
						c.Cfg.Save();
					}
					Visit selfVisit29;
					if (online.TryGetValue(remoteIp, out selfVisit29)) selfVisit29.Name = selfName29;
					me.Name = selfName29;
				}
				else if (renameOp29 == "renamePeer29")
				{
					bool canManageNames29 = Admin(c) || MemberAdmin(c);
					if (!canManageNames29) throw new ArgumentException("仅管理员可修改访客备注");
					string peerDk29 = Field(b, "dk");
					string peerIp29 = Field(b, "ip");
					string peerChatId29 = Field(b, "peer");
					string remarkName29 = CleanDisplayName29(Field(b, "name"));
					Member targetMember29 = clients.Values.FirstOrDefault(x => x.Id == peerChatId29);
					if (targetMember29 != null)
					{
						if (peerDk29 == "") peerDk29 = targetMember29.Device;
						if (peerIp29 == "") peerIp29 = targetMember29.Ip;
					}
					Visit targetVisit29 = null;
					if (peerIp29 != "") online.TryGetValue(peerIp29, out targetVisit29);
					if (targetVisit29 == null && peerDk29 != "")
						targetVisit29 = online.Values.FirstOrDefault(v => ChatDeviceForBrowser29(v.Browser) == peerDk29);
					if (targetVisit29 == null && peerIp29 != "") history.TryGetValue(peerIp29, out targetVisit29);
					if (targetVisit29 != null && (targetVisit29.Manager || targetVisit29.Super))
						throw new ArgumentException("管理员名称请由本人修改，不能设置访客备注");
					if (peerDk29 == "" && targetVisit29 != null) peerDk29 = ChatDeviceForBrowser29(targetVisit29.Browser);
					if (peerIp29 == "" && targetVisit29 != null) peerIp29 = targetVisit29.Ip;
					if (peerDk29 == "" && peerIp29 == "") throw new ArgumentException("请选择要备注的设备");
					if (remarkName29 == "")
						RemoveNameKey29(c.Cfg.PeerRemarks29, peerDk29, peerIp29);
					else
						RememberNameKey29(c.Cfg.PeerRemarks29, peerDk29, peerIp29, remarkName29);
					c.Cfg.Save();
					if (targetVisit29 != null && remarkName29 != "") targetVisit29.Name = remarkName29;
					foreach (Member cm in clients.Values.Where(x => (peerDk29 != "" && x.Device == peerDk29) || (peerIp29 != "" && x.Ip == peerIp29)))
						cm.Name = DisplayName29(c.Cfg, cm.Ip, cm.Device, cm.Name);
				}
				else if (renameOp29 == "recall29")
				{
					long recallSeq29 = 0;
					if (!long.TryParse(Field(b, "seq"), out recallSeq29) || recallSeq29 <= 0)
						throw new ArgumentException("撤回的消息无效");
					Line recallLine29 = messages.FirstOrDefault(x => x.Seq == recallSeq29);
					if (recallLine29 == null) throw new ArgumentException("这条消息已失效，无法撤回");
					if (recallLine29.From != me.Id) throw new ArgumentException("只能撤回自己发的消息");
					if ((now - recallLine29.Time).TotalSeconds > 120.0)
						throw new ArgumentException("超过 2 分钟，无法撤回");
					Dispose4(recallLine29);
                    List<Line> keep29 = messages.Where(x => x.Seq != recallSeq29).ToList();
					messages.Clear();
					foreach (Line kept29 in keep29) messages.Enqueue(kept29);
					recalled29.Add(recallSeq29);
					while (recalled29.Count > 200) recalled29.RemoveAt(0);
				}
				string meFallback29 = me.Host ? (CleanDisplayName29(c.Cfg.Name) != "" ? CleanDisplayName29(c.Cfg.Name) : me.Name) : me.Name;
				me.Name = DisplayName29(c.Cfg, remoteIp, me.Device, meFallback29);
                if(Field(b,"op")=="chat4")return Transfer4(c,b,me,now);
                if(Field(b,"op")=="chatRead28"){
                    string token=Field(b,"attachment");
                    Line item=messages.FirstOrDefault(m=>m.Data28!=null && m.Token28==token && (m.To==""||m.To==me.Id||m.From==me.Id||(m.To.StartsWith("@ip:")&&m.To=="@ip:"+ChatIp29(c,me))));
                    if(item==null||Field(b,"me")!=me.Id)throw new ArgumentException("附件已过期或无权访问");
                    b["result28"]=item;
                    return null;
                }
				Member[] source = clients.Values.Where((Member x) => (now - x.Seen).TotalSeconds < IdleSeconds).ToArray();
				if (sending)
				{
					if (Field(b, "me") != me.Id)
					{
						throw new ArgumentException("聊天身份已更换，请刷新");
					}
					string text4 = Field(b, "text").Trim();
                    object binary;
                    byte[] data=b.TryGetValue("binary28",out binary)?binary as byte[]:null;
                    if(data!=null && (Regex.IsMatch(text4,@"^(con|prn|aux|nul|com[0-9]|lpt[0-9])\.",RegexOptions.IgnoreCase)||text4.Length>160 || text4.IndexOfAny(Path.GetInvalidFileNameChars())>=0 ||
                        !Regex.IsMatch(text4,@"\.(png|jpg|jpeg|gif|webp|bmp|heic|heif|pdf|txt|md|csv|docx?|xlsx?|pptx?|rtf|zip|7z|rar|mp3|wav|m4a|mp4|mov)$",RegexOptions.IgnoreCase)))
                        throw new ArgumentException("不支持此文件类型或文件名");
					string to = Field(b, "to");
					if (text4.Length < 1 || text4.Length > 500)
					{
						throw new ArgumentException("请输入 1 至 500 字");
					}
					if ((now - me.Sent).TotalMilliseconds < 350.0)
					{
						throw new ArgumentException("发送太快，请稍后再试");
					}
					bool toGroup29 = to.StartsWith("@ip:");
					if (to != "" && (to == me.Id || !(toGroup29 ? source.Any((Member x) => ChatIp29(c, x) == to.Substring(4) && x.Id != me.Id) : source.Any((Member x) => x.Id == to))))
					{
						throw new ArgumentException("对方已离线或切换了账号");
					}
					me.Sent = now;
					messages.Enqueue(new Line
					{
						Seq = ++sequence,
						From = me.Id,
						To = to,
						Name = me.Name,
						Time = now,
                    Data28=data, Token28=data==null?null:Guid.NewGuid().ToString("N"),
						Body = text4
					});
                    while(messages.Count>200 || messages.Sum(m=>m.Data28==null?0:m.Data28.Length)>64*1024*1024)
					{
						Dispose4(messages.Dequeue());
					}
				}
				long after;
				if (!long.TryParse(Field(b, "after"), out after) || Field(b, "me") != me.Id)
				{
					after = 0L;
				}
				IEnumerable<string> source2 = source.Select((Member x) => {
					string memberFallback29 = x.Host ? (CleanDisplayName29(c.Cfg.Name) != "" ? CleanDisplayName29(c.Cfg.Name) : x.Name) : x.Name;
					string memberName29 = DisplayName29(c.Cfg, x.Ip, x.Device, memberFallback29);
					x.Name = memberName29;
					string memberIp29 = ChatIp29(c, x);
					return "{\"id\":" + MiniJson.Q(x.Id) + ",\"name\":" + MiniJson.Q(memberName29) + ",\"host\":" + (x.Host ? "true" : "false") + ",\"dk\":" + MiniJson.Q(x.Device) + ",\"ip\":" + MiniJson.Q(memberIp29) + "}";
				});
				List<Line> source3 = messages.Where((Line x) => x.Seq > after && (x.To == "" || x.To == me.Id || x.From == me.Id || (x.To.StartsWith("@ip:") && x.To == "@ip:" + ChatIp29(c, me)))).OrderBy(x=>x.Seq).ToList();
				foreach (Line line29 in source3)
				{
					Member sender29 = clients.Values.FirstOrDefault(x => x.Id == line29.From);
					if (sender29 != null)
					{
						string senderFallback29 = sender29.Host ? (CleanDisplayName29(c.Cfg.Name) != "" ? CleanDisplayName29(c.Cfg.Name) : line29.Name) : line29.Name;
						line29.Name = DisplayName29(c.Cfg, sender29.Ip, sender29.Device, senderFallback29);
					}
				}
				return "{\"me\":" + MiniJson.Q(me.Id) + ",\"local\":" + (IsHost(c) ? "true" : "false") + ",\"recalled\":[" + string.Join(",", recalled29.Select((long x) => x.ToString()).ToArray()) + "],\"people\":[" + string.Join(",", source2.ToArray()) + "],\"lines\":[" + string.Join(",", source3.Select((Line x) => x.Json()).ToArray()) + "]}";
			}
		}

		[System.Runtime.InteropServices.DllImport("iphlpapi.dll")]
 static extern int GetIpNetTable(IntPtr table,ref int bytes,bool sorted);
 // Only match the connected peer in the local IPv4 neighbour cache.
 static string NormalizePeerIp30(string ip){
  IPAddress addr;if(!IPAddress.TryParse((ip??"").Trim(),out addr))return ip??"";
  if(IPAddress.IsLoopback(addr)||addr.AddressFamily==System.Net.Sockets.AddressFamily.InterNetworkV6&&addr.IsIPv4MappedToIPv6)return "127.0.0.1";
  return addr.ToString();
 }
 static string LocalDevice(HttpCtx c){
  IPAddress addr;if(!IPAddress.TryParse(c.Req.RemoteIp,out addr))return "";
  if(IPAddress.IsLoopback(addr)||addr.ToString()==c.Req.LocalIp)return "host:127.0.0.1";
  var ip=addr.GetAddressBytes();if(ip.Length!=4)return "";
  IntPtr p=IntPtr.Zero;
  try{
   int n=0;GetIpNetTable(p,ref n,false);if(n<4||n>4194304)return "";
   p=Marshal.AllocHGlobal(n);if(GetIpNetTable(p,ref n,false)!=0)return "";
   for(int i=0;i<Marshal.ReadInt32(p)&&i<(n-4)/24;i++){
    int off=4+i*24;
    if(Marshal.ReadInt32(p,off+16)!=BitConverter.ToInt32(ip,0)||Marshal.ReadInt32(p,off+4)!=6||Marshal.ReadInt32(p,off+20)<3)continue;
    byte[] mac=new byte[6];Marshal.Copy(IntPtr.Add(p,off+8),mac,0,6);
    if(mac.All(x=>x==0)||(mac[0]&1)!=0)return "";
    return addr+"|"+BitConverter.ToString(mac);
   }
  }catch{}finally{if(p!=IntPtr.Zero)Marshal.FreeHGlobal(p);}
  return "";
 }
 bool SuperAdmin(HttpCtx c){
  lock(sync){Visit v;return MemberAdmin(c)&&online.TryGetValue(c.Req.RemoteIp,out v)&&v.Super;}
 }
 internal static string DeviceKey(HttpCtx c, bool issue = false)
  {
   string local=LocalDevice(c);
   if(local!="")using(var h=SHA256.Create())return "device:"+BitConverter.ToString(h.ComputeHash(Encoding.UTF8.GetBytes(local))).Replace("-","");
			if (!(c.Req.S is SslStream))
			{
				return "";
			}
			string text = "";
			string[] array = c.Req.Header("Cookie", "").Split(';');
			foreach (string text2 in array)
			{
				string text3 = text2.Trim();
				if (text3.StartsWith("__Host-QSDevice=", StringComparison.Ordinal))
				{
					text = text3.Substring("__Host-QSDevice=".Length);
				}
			}
			if (text.Length != 64 || !text.All(Uri.IsHexDigit))
			{
				if (!issue)
				{
					return "";
				}
				text = Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N");
				c.Resp.Headers.Add(new KeyValuePair<string, string>("Set-Cookie", "__Host-QSDevice=" + text + "; Path=/; Secure; HttpOnly; SameSite=Lax; Max-Age=34560000"));
			}
			using (SHA256 sHA = SHA256.Create())
			{
				return "device:" + BitConverter.ToString(sHA.ComputeHash(Encoding.ASCII.GetBytes(text))).Replace("-", "");
			}
		}

		internal Dictionary<string, string> OnlineDevices()
		{
			lock (sync)
			{
				Dictionary<string, string> dictionary = new Dictionary<string, string>();
				foreach (Member item in clients.Values.OrderBy((Member x) => x.Seen))
				{
					if (!item.Host && !string.IsNullOrEmpty(item.Device) && online.ContainsKey(item.Ip) && !((Clock() - item.Seen).TotalSeconds >= IdleSeconds))
					{
						dictionary[item.Device] = item.Kind + "|" + item.Ip + "|" + item.Name;
					}
				}
				return dictionary;
			}
		}
	}
	internal static class Appearance
	{
		private static readonly object gate = new object();

		internal static string PathName = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "LanDisk", "appearance11.json");

		private static string settings;

		private static string image = "";

		private static string rev = "none";

		private static bool loaded;

		private static string Field(Dictionary<string, object> b, string name)
		{
			object value;
			if (!b.TryGetValue(name, out value))
			{
				return "";
			}
			return Convert.ToString(value);
		}

		private static string Validate(Dictionary<string, object> b, out string data)
		{
			int result;
			int result2;
			if (!int.TryParse(Field(b, "blur"), out result) || result < 0 || result > 80 || !int.TryParse(Field(b, "alpha"), out result2) || result2 < 0 || result2 > 100)
			{
				throw new IOException();
			}
			data = Field(b, "image");
			if (data != "")
			{
				if (data.Length > 12582912 || !data.StartsWith("data:image/jpeg;base64,"))
				{
					throw new IOException();
				}
				byte[] array = Convert.FromBase64String(data.Substring(23));
				if (array.Length < 4 || array[0] != byte.MaxValue || array[1] != 216 || array[2] != byte.MaxValue)
				{
					throw new IOException();
				}
			}
			return "\"blur\":" + result + ",\"alpha\":" + result2 + ",\"glass\":" + ((Field(b, "glass") == "on") ? "\"on\"" : "\"off\"");
		}

		internal static string Run(HttpCtx ctx, Dictionary<string, object> b, bool write)
		{
			if (ctx.Req.Method != "POST" || ctx.Req.Header("X-QuickShare", "") != "1" || !ctx.Cfg.Running)
			{
				throw new IOException();
			}
			bool flag = VisitorGate.Admin(ctx);
			if (!write || flag)
			{
				lock (gate)
				{
					if (!loaded)
					{
						if (File.Exists(PathName))
						{
							Dictionary<string, object> b2 = (Dictionary<string, object>)MiniJson.Parse(File.ReadAllText(PathName));
							settings = Validate(b2, out image);
							rev = Guid.NewGuid().ToString("N");
						}
						loaded = true;
					}
					if (write)
					{
						if (Field(b, "rev") != rev)
						{
							throw new IOException();
						}
						if (!b.ContainsKey("image"))
						{
							b["image"] = image;
						}
						string data;
						string text = Validate(b, out data);
						Directory.CreateDirectory(Path.GetDirectoryName(PathName));
						string text2 = PathName + ".new";
						File.WriteAllText(text2, "{" + text + ",\"image\":" + MiniJson.Q(data) + "}", new UTF8Encoding(false));
						if (File.Exists(PathName))
						{
							File.Replace(text2, PathName, null);
						}
						else
						{
							File.Move(text2, PathName);
						}
						settings = text;
						image = data;
						rev = Guid.NewGuid().ToString("N");
					}
					string text3 = ((settings != null && rev != Field(b, "rev") && !write) ? ("," + settings + ",\"image\":" + MiniJson.Q(image)) : "");
					return "{\"ok\":true,\"admin\":" + (flag ? "true" : "false") + ",\"rev\":\"" + rev + "\"" + text3 + "}";
				}
			}
			throw new IOException();
		}
	}
	internal static class Lan
	{
		internal static bool Private(IPAddress ip)
		{
			if (ip.AddressFamily != AddressFamily.InterNetwork)
			{
				return false;
			}
			byte[] addressBytes = ip.GetAddressBytes();
			if (addressBytes[0] != 10 && (addressBytes[0] != 192 || addressBytes[1] != 168) && (addressBytes[0] != 172 || addressBytes[1] < 16 || addressBytes[1] > 31))
			{
				if (addressBytes[0] == 169)
				{
					return addressBytes[1] == 254;
				}
				return false;
			}
			return true;
		}

		internal static bool OnLink(string ip, IPAddress local = null)
		{
			IPAddress address;
			if (!IPAddress.TryParse(ip, out address) || address.ToString() != ip)
			{
				return false;
			}
			if (address.Equals(IPAddress.Loopback))
			{
				if (local != null)
				{
					return local.Equals(IPAddress.Loopback);
				}
				return true;
			}
			if (!Private(address))
			{
				return false;
			}
			try
			{
				byte[] peer = address.GetAddressBytes();
				NetworkInterface[] allNetworkInterfaces = NetworkInterface.GetAllNetworkInterfaces();
				foreach (NetworkInterface networkInterface in allNetworkInterfaces)
				{
					if (networkInterface.OperationalStatus != OperationalStatus.Up || (networkInterface.NetworkInterfaceType != NetworkInterfaceType.Ethernet && networkInterface.NetworkInterfaceType != NetworkInterfaceType.Wireless80211))
					{
						continue;
					}
					foreach (UnicastIPAddressInformation unicastAddress in networkInterface.GetIPProperties().UnicastAddresses)
					{
						if (Private(unicastAddress.Address) && (local == null || unicastAddress.Address.Equals(local)))
						{
							byte[] host = unicastAddress.Address.GetAddressBytes();
							byte[] mask = unicastAddress.IPv4Mask.GetAddressBytes();
							if (mask[0] == byte.MaxValue && Enumerable.Range(0, 4).All((int num) => (peer[num] & mask[num]) == (host[num] & mask[num])))
							{
								return true;
							}
						}
					}
				}
			}
			catch
			{
			}
			return false;
		}

		internal static bool LocalPath(string path)
		{
			try
			{
				if (Path.DirectorySeparatorChar != '/')
				{
					if (path.Length < 3 || path[1] != ':' || path[2] != '\\' || !char.IsLetter(path[0]))
					{
						return false;
					}
					DriveInfo driveInfo = new DriveInfo(path.Substring(0, 3));
					if (driveInfo.DriveType != DriveType.Fixed && driveInfo.DriveType != DriveType.Removable && driveInfo.DriveType != DriveType.CDRom && driveInfo.DriveType != DriveType.Ram)
					{
						return false;
					}
				}
				return Path.IsPathRooted(path);
			}
			catch
			{
				return false;
			}
		}

		internal static bool IsPlainPeer276(string ip,int port){
            try{
                var req=State(ip,port,true);req.Timeout=req.ReadWriteTimeout=2200;
                using(var response=req.GetResponse())using(var r=new StreamReader(response.GetResponseStream())){
                    var state=MiniJson.Parse(r.ReadToEnd()) as Dictionary<string,object>;
                    return state!=null&&state.ContainsKey("running")&&(state.ContainsKey("shareName")||state.ContainsKey("share"));
                }
            }catch{return false;}
        }
        static readonly Dictionary<string,string> accepted=new Dictionary<string,string>(), pending=new Dictionary<string,string>();
        internal static string Pending(string ip,int port){
            lock(accepted){string f;return pending.TryGetValue(ip+":"+port,out f)?f:null;}
        }
        internal static bool ConfirmPeer(string ip,int port,string f){
            lock(accepted){
                if(String.IsNullOrEmpty(f)||Pending(ip,port)!=f)return false;
                string prior;
                if(accepted.TryGetValue(ip+":"+port,out prior))return prior==f;
                accepted[ip+":"+port]=f;return true;
            }
        }
        internal static RemoteCertificateValidationCallback CheckPeer(string ip,int port,Action<string> challenge=null){
            return delegate(object sender,X509Certificate raw,X509Chain chain,SslPolicyErrors errors){
                string key=ip+":"+port;
                lock(accepted){
                    pending.Remove(key);
                    if(raw==null)return false;
                    using(var cert=new X509Certificate2(raw)){
                        string fp=Fingerprint(cert),saved;
                        if(errors!=SslPolicyErrors.None){
                            if(errors!=SslPolicyErrors.RemoteCertificateChainErrors||chain==null||chain.ChainStatus.Length==0||
                                chain.ChainStatus.Any(s=>(s.Status & ~(X509ChainStatusFlags.UntrustedRoot|X509ChainStatusFlags.PartialChain))!=0)||
                                DateTime.Now<cert.NotBefore||DateTime.Now>cert.NotAfter)return false;
                            pending[key]=fp;
                            if(challenge!=null&&!accepted.ContainsKey(key))challenge(fp);
                        }
                        if(accepted.TryGetValue(key,out saved))return fp==saved;
                        return errors==SslPolicyErrors.None;
                    }
                }
            };
        }
        internal static HttpWebRequest State(string ip, int port,bool plain=false)
		{
			if (!OnLink(ip))
			{
				throw new IOException("仅支持同一局域网内的 IPv4 地址");
			}
			HttpWebRequest httpWebRequest = (HttpWebRequest)WebRequest.Create((plain?"http://":"https://") + ip + ":" + port + "/api/state");
			httpWebRequest.Proxy = null;
            if(!plain){httpWebRequest.ServerCertificateValidationCallback=CheckPeer(ip,port);}
            httpWebRequest.AllowAutoRedirect = false;
            return httpWebRequest;
		}

		internal static string Fingerprint(X509Certificate2 cert)
		{
			using (SHA256 sHA = SHA256.Create())
			{
				return BitConverter.ToString(sHA.ComputeHash(cert.RawData)).Replace("-", ":");
			}
		}

		internal static void Reveal(HttpCtx ctx, string path)
		{
			if (!VisitorGate.Admin(ctx) || !VisitorGate.IsLocalRequest(ctx) || !LocalPath(path))
			{
				throw new IOException("仅主机本地网页可用");
			}
			string text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
			if (!File.Exists(text))
			{
				throw new IOException("Windows 资源管理器不可用");
			}
			try
			{
				string arguments = (Directory.Exists(path) ? ("\"" + path + "\"") : ("/select,\"" + path + "\""));
				ProcessStartInfo processStartInfo = new ProcessStartInfo(text, arguments);
				processStartInfo.UseShellExecute = false;
				using (Process.Start(processStartInfo))
				{
				}
			}
			catch
			{
				throw new IOException("无法打开资源管理器");
			}
		}
	}
	internal static class Tls
	{
		private const string prefix = "CN=QuickShare Local ";

		private static readonly object gate = new object();

		private static volatile X509Certificate2 authority;

		internal static volatile string CertificateIp = "";

		internal static X509Certificate2 GetCert()
		{
			lock (gate)
			{
				string text = Util.LocalIP();
				string text2 = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LanDisk");
				Directory.CreateDirectory(text2);
				string text3 = Path.Combine(text2, "https-v2-" + text + ".dpapi");
				if (File.Exists(text3))
				{
					byte[] buffer = ProtectedData.Unprotect(File.ReadAllBytes(text3), null, DataProtectionScope.CurrentUser);
					using (BinaryReader binaryReader = new BinaryReader(new MemoryStream(buffer)))
					{
						X509Certificate2 x509Certificate = new X509Certificate2(binaryReader.ReadBytes(binaryReader.ReadInt32()));
						X509Certificate2 x509Certificate2 = new X509Certificate2(binaryReader.ReadBytes(binaryReader.ReadInt32()), "", X509KeyStorageFlags.UserKeySet);
						if (x509Certificate2.HasPrivateKey && x509Certificate2.NotAfter > DateTime.Now.AddDays(10.0) && x509Certificate2.Issuer == x509Certificate.Subject)
						{
							authority = x509Certificate;
							CertificateIp = text;
							return x509Certificate2;
						}
						x509Certificate.Dispose();
						x509Certificate2.Dispose();
					}
				}
				byte[] ca;
				byte[] server;
				Issue(text, out ca, out server);
				using (MemoryStream memoryStream = new MemoryStream())
				{
					using (BinaryWriter binaryWriter = new BinaryWriter(memoryStream))
					{
						binaryWriter.Write(ca.Length);
						binaryWriter.Write(ca);
						binaryWriter.Write(server.Length);
						binaryWriter.Write(server);
						binaryWriter.Flush();
						string text4 = text3 + ".tmp";
						File.WriteAllBytes(text4, ProtectedData.Protect(memoryStream.ToArray(), null, DataProtectionScope.CurrentUser));
						if (File.Exists(text3))
						{
							File.Replace(text4, text3, null);
						}
						else
						{
							File.Move(text4, text3);
						}
					}
				}
				authority = new X509Certificate2(ca);
				X509Certificate2 result = new X509Certificate2(server, "", X509KeyStorageFlags.UserKeySet);
				CertificateIp = text;
				return result;
			}
		}

		internal static void Issue(string ip, out byte[] ca, out byte[] server)
		{
			DateTimeOffset notBefore = DateTimeOffset.UtcNow.AddHours(-12.0);
			using (RSA key = RSA.Create(2048))
			{
				using (RSA rSA = RSA.Create(2048))
				{
					CertificateRequest certificateRequest = new CertificateRequest("CN=QuickShare Local " + Guid.NewGuid().ToString("N"), key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
					certificateRequest.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, true, 0, true));
					certificateRequest.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.CrlSign | X509KeyUsageFlags.KeyCertSign, true));
					X509SubjectKeyIdentifierExtension x509SubjectKeyIdentifierExtension = new X509SubjectKeyIdentifierExtension(certificateRequest.PublicKey, false);
					certificateRequest.CertificateExtensions.Add(x509SubjectKeyIdentifierExtension);
					using (X509Certificate2 x509Certificate = certificateRequest.CreateSelfSigned(notBefore.AddDays(-1.0), notBefore.AddDays(400.0)))
					{
						ca = x509Certificate.RawData;
						CertificateRequest certificateRequest2 = new CertificateRequest("CN=QuickShare LAN", rSA, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
						certificateRequest2.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));
						certificateRequest2.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.KeyEncipherment | X509KeyUsageFlags.DigitalSignature, true));
						certificateRequest2.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(new OidCollection
						{
							new Oid("1.3.6.1.5.5.7.3.1")
						}, false));
						certificateRequest2.CertificateExtensions.Add(new X509SubjectKeyIdentifierExtension(certificateRequest2.PublicKey, false));
						byte[] rawData = new byte[4] { 48, 22, 128, 20 }.Concat(x509SubjectKeyIdentifierExtension.RawData.Skip(2)).ToArray();
						certificateRequest2.CertificateExtensions.Add(new X509Extension("2.5.29.35", rawData, false));
						SubjectAlternativeNameBuilder subjectAlternativeNameBuilder = new SubjectAlternativeNameBuilder();
						subjectAlternativeNameBuilder.AddDnsName("localhost");
						subjectAlternativeNameBuilder.AddIpAddress(IPAddress.Loopback);
						if (ip != "127.0.0.1")
						{
							subjectAlternativeNameBuilder.AddIpAddress(IPAddress.Parse(ip));
						}
						certificateRequest2.CertificateExtensions.Add(subjectAlternativeNameBuilder.Build());
						byte[] array = Guid.NewGuid().ToByteArray();
						array[0] &= 127;
						using (X509Certificate2 certificate = certificateRequest2.Create(x509Certificate, notBefore, notBefore.AddDays(365.0), array))
						{
							using (X509Certificate2 x509Certificate2 = certificate.CopyWithPrivateKey(rSA))
							{
								server = x509Certificate2.Export(X509ContentType.Pfx, "");
							}
						}
					}
				}
			}
		}

		private static bool Trusted(X509Certificate2 root)
		{
			using (X509Store x509Store = new X509Store(StoreName.Root, StoreLocation.CurrentUser))
			{
				x509Store.Open(OpenFlags.ReadOnly);
				return x509Store.Certificates.Contains(root);
			}
		}

		private static void Install(X509Certificate2 root)
		{
			if (Trusted(root))
			{
				MessageBox.Show("当前 Windows 用户已信任此证书。请完全退出并重新打开浏览器。", "局域网 HTTPS");
				return;
			}
			string text = "是否将这台共享主机的专用根证书加入当前 Windows 用户的受信任根证书库？\n\n请核对主机显示的根证书 SHA-256 指纹。只信任自己的主机或已确认来源的证书。信任根证书会影响当前用户的其他应用。\n\n" + Lan.Fingerprint(root) + "\n\n到期日 " + root.NotAfter.ToString("yyyy-MM-dd");
			if (MessageBox.Show(text, "确认信任共享主机", MessageBoxButtons.YesNo, MessageBoxIcon.Exclamation, MessageBoxDefaultButton.Button2) == DialogResult.Yes)
			{
				using (X509Store x509Store = new X509Store(StoreName.Root, StoreLocation.CurrentUser))
				{
					x509Store.Open(OpenFlags.ReadWrite);
					x509Store.Add(root);
				}
				MessageBox.Show(Trusted(root) ? "信任已添加。请完全退出浏览器后重新打开 HTTPS 链接。" : "未能添加信任，请检查系统策略。", "局域网 HTTPS");
			}
		}

		internal static void Local(bool onlyIfNeeded)
		{
			try
			{
				X509Certificate2 x509Certificate = authority;
				if (x509Certificate == null)
				{
					if (!onlyIfNeeded)
					{
						MessageBox.Show("请等待证书初始化完成。");
					}
				}
				else if (!onlyIfNeeded || !Trusted(x509Certificate))
				{
					Install(x509Certificate);
				}
			}
			catch (Exception ex)
			{
				MessageBox.Show("无法设置证书信任：" + ex.Message);
			}
		}

		        internal static string Guide273(string url,X509Certificate2 root,DateTime expiry){
            string fp=Lan.Fingerprint(root);
            return "熙俊快传   /   新设备接入\r\n\r\n"+
                "共享地址    "+url+"\r\n服务证书有效期至    "+expiry.ToString("yyyy-MM-dd")+"\r\n"+
                "专用根证书    "+root.Subject+"\r\nSHA-256    "+fp+"\r\n\r\n"+
                "请在共享主机上右键点击「HTTPS」，选择「新设备接入 · 导出证书与说明」，将主机显示的指纹与收到的证书逐位核对。只靠本说明里的指纹无法确认来源。请通过你信任的途径传送证书。来源不明或指纹不符时不要安装。信任根证书会影响设备上的其他应用。\r\n\r\n"+
                "1   连接同一个局域网，解压后再打开 .cer 文件。接入包只有公开证书和说明，不含私钥或共享密码。\r\n\r\n"+
                "2   仅在你管理的设备上安装并信任已核实的证书。\r\n"+
                "Windows   打开熙俊快传，右键共享链接，选择「导入其他共享主机证书」。也可以在证书向导中为当前用户选择「受信任的根证书颁发机构」。\r\n"+
                "iPhone / iPad   打开证书后在设置中安装已下载的描述文件。进入「设置 → 通用 → 关于本机 → 证书信任设置」，为核对过的证书启用完全信任。\r\n"+
                "Android   在系统设置中搜索「安装证书」，选择 CA 证书并按系统提示操作。不同品牌菜单可能不同，部分应用不接受用户添加的 CA。\r\n"+
                "Mac   用「钥匙串访问」导入到登录钥匙串，核对证书后在「信任」下设置 SSL 信任。\r\n\r\n"+
                "3   重开系统浏览器，访问上方的完整 HTTPS 地址。若仍警告，停止访问，检查时间、共享地址和指纹。微信等应用可能另有信任策略。\r\n\r\n"+
                "主机更换 IP 或续签后，指纹可能变化。请重新核对。建议在路由器中为主机保留固定的局域网 IP。停止使用后可移除上方名称对应的专用根证书。\r\n";
        }

        internal static void SaveKit273(Stream output,string url,X509Certificate2 root,DateTime expiry){
            using(var zip=new ZipArchive(output,ZipArchiveMode.Create,true)){
                using(var dst=zip.CreateEntry("QuickShare-LAN.cer").Open()){
                    byte[] data=root.Export(X509ContentType.Cert);
                    dst.Write(data,0,data.Length);
                }
                using(var writer=new StreamWriter(zip.CreateEntry("新设备接入说明.txt").Open(),new UTF8Encoding(true))){
                    writer.Write(Guide273(url,root,expiry));
                }
            }
        }
        internal static void Setup273(Form owner,HttpServer server){
            try{
                X509Certificate2 ca=authority,leaf=server.Cert;
                string ip=CertificateIp;
                if(ca==null||leaf==null||!server.Running||leaf.Issuer!=ca.Subject||ip!=Util.LocalIP()||ip=="127.0.0.1"||leaf.NotAfter<=DateTime.Now||leaf.NotBefore>DateTime.Now){
                    MessageBox.Show(owner,"当前证书与局域网地址未就绪。请检查网络和系统时间，然后点击「自动检测 IP」。","新设备接入");
                    return;
                }
                string url="https://"+ip+":"+server.Port+"/files/";
                string fp=Lan.Fingerprint(ca);
                using(var form=new Form{Text="熙俊快传   /   新设备接入",Font=UiTheme.F(9.5f),BackColor=UiTheme.Card,ForeColor=UiTheme.Text,StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(574,472),MinimizeBox=false,MaximizeBox=false,FormBorderStyle=FormBorderStyle.FixedDialog,AutoScaleMode=AutoScaleMode.Dpi}){
                    var title=new Label{Text="在新设备上打开共享",Font=UiTheme.FB(14f),AutoSize=true,Location=new Point(22,20)};
                    var addr=new Label{Text=url,AutoSize=true,Location=new Point(23,58),ForeColor=Color.LightSteelBlue};
                    var status=new Label{Text=(Trusted(ca)?"本机已信任":"本机尚未信任")+"   ·   仅限本局域网   ·   服务证书到期 "+leaf.NotAfter.ToString("yyyy-MM-dd"),AutoSize=true,Location=new Point(23,87),ForeColor=UiTheme.Sub};
                    var guide=new TextBox{Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,BackColor=UiTheme.BgBot,ForeColor=UiTheme.Text,BorderStyle=BorderStyle.None,Text=Guide273(url,ca,leaf.NotAfter),Location=new Point(24,121),Size=new Size(526,258)};
                    var export=new RoundedButton{Text="导出接入包",Size=new Size(124,34),Location=new Point(426,409)};
                    var copy=new RoundedButton{Text="复制 SHA-256",Size=new Size(131,34),Location=new Point(285,409),Fill=UiTheme.Ghost,FillHover=UiTheme.GhostHover};
                    var done=new RoundedButton{Text="关闭",Size=new Size(90,34),Location=new Point(24,409),Fill=UiTheme.Ghost,FillHover=UiTheme.GhostHover};
                    done.Click+=delegate{form.Close();};
                    copy.Click+=delegate{try{Clipboard.SetText(fp);copy.Text="指纹已复制";}catch{MessageBox.Show(form,"请直接选中并复制说明中的指纹。");}};
                    export.Click+=delegate{
                        try{
                            using(var picker=new SaveFileDialog{Filter="公开证书与说明 (*.zip)|*.zip",FileName="QuickShare-"+ip+"-Setup.zip",OverwritePrompt=true}){
                                if(picker.ShowDialog(form)!=DialogResult.OK)return;
                                if(ca!=authority||server.Cert!=leaf||ip!=Util.LocalIP()){MessageBox.Show(form,"地址或证书已变化，请重新打开接入窗口。");return;}
                                using(var contents=new MemoryStream()){
                                    SaveKit273(contents,url,ca,leaf.NotAfter);
                                    File.WriteAllBytes(picker.FileName,contents.ToArray());
                                }
                                MessageBox.Show(form,"已保存公开证书和接入说明。请在新设备上核对主机显示的 SHA-256 指纹。","导出成功");
                            }
                        }catch(Exception ex){MessageBox.Show(form,"导出失败 "+ex.Message);}
                    };
                    form.Controls.AddRange(new Control[]{title,addr,status,guide,export,copy,done});
                    form.Shown+=delegate{guide.Select(0,0);guide.ScrollToCaret();};
                    form.ShowDialog(owner);
                }
            }catch(Exception e){MessageBox.Show(owner,"无法读取证书信息 "+e.Message);}
        }

        internal static void Export()
		{
			X509Certificate2 x509Certificate = authority;
			if (x509Certificate == null)
			{
				MessageBox.Show("请等待证书初始化完成。");
				return;
			}
			try
			{
				MessageBox.Show("共享主机根证书 SHA-256 指纹\n\n" + Lan.Fingerprint(x509Certificate) + "\n\n请让访问设备核对此指纹。下一步可导出公开证书。", "导出局域网证书");
				SaveFileDialog saveFileDialog = new SaveFileDialog();
				saveFileDialog.FileName = "QuickShare-" + Util.LocalIP() + ".cer";
				saveFileDialog.Filter = "公钥证书 (*.cer)|*.cer";
				using (SaveFileDialog saveFileDialog2 = saveFileDialog)
				{
					if (saveFileDialog2.ShowDialog() == DialogResult.OK)
					{
						File.WriteAllBytes(saveFileDialog2.FileName, x509Certificate.RawData);
					}
				}
			}
			catch (Exception ex)
			{
				MessageBox.Show("导出失败：" + ex.Message);
			}
		}

		internal static void Import()
		{
			try
			{
				OpenFileDialog openFileDialog = new OpenFileDialog();
				openFileDialog.Title = "选择共享主机导出的 .cer 公开证书";
				openFileDialog.Filter = "QuickShare 证书 (*.cer)|*.cer";
				using (OpenFileDialog openFileDialog2 = openFileDialog)
				{
					if (openFileDialog2.ShowDialog() != DialogResult.OK)
					{
						return;
					}
					byte[] rawData = File.ReadAllBytes(openFileDialog2.FileName);
					if (X509Certificate2.GetCertContentType(rawData) != X509ContentType.Cert)
					{
						throw new InvalidDataException();
					}
					using (X509Certificate2 x509Certificate = new X509Certificate2(rawData))
					{
						X509BasicConstraintsExtension x509BasicConstraintsExtension = x509Certificate.Extensions.OfType<X509BasicConstraintsExtension>().FirstOrDefault();
						if (!x509Certificate.Subject.StartsWith("CN=QuickShare Local ", StringComparison.Ordinal) || x509Certificate.Issuer != x509Certificate.Subject || x509Certificate.HasPrivateKey || x509Certificate.NotBefore > DateTime.Now || x509Certificate.NotAfter <= DateTime.Now || x509BasicConstraintsExtension == null || !x509BasicConstraintsExtension.CertificateAuthority || !x509BasicConstraintsExtension.HasPathLengthConstraint || x509BasicConstraintsExtension.PathLengthConstraint != 0)
						{
							throw new InvalidDataException("不是有效的 QuickShare 专用根证书");
						}
						Install(x509Certificate);
					}
				}
			}
			catch (Exception ex)
			{
				MessageBox.Show("导入失败：" + ex.Message);
			}
		}
	}
	internal static class DomainName
	{
		private static int Length(byte[] data, ref int i)
		{
			int num = data[i++];
			if (num < 128)
			{
				return num;
			}
			int num2 = num & 0x7F;
			if (num2 < 1 || num2 > 3)
			{
				throw new FormatException();
			}
			num = 0;
			while (num2-- > 0)
			{
				num = (num << 8) | data[i++];
			}
			return num;
		}

		internal static bool Matches(X509Certificate2 cert, string name)
		{
			if (string.IsNullOrEmpty(name) || Uri.CheckHostName(name) != UriHostNameType.Dns || name.Length > 253 || !name.Contains(".") || name.EndsWith(".") || name.Any((char ch) => ch > '\u007f' || ch == '_'))
			{
				return false;
			}
			try
			{
				X509Extension x509Extension = cert.Extensions["2.5.29.17"];
				if (x509Extension == null)
				{
					return false;
				}
				byte[] rawData = x509Extension.RawData;
				int i = 0;
				if (rawData[i++] != 48 || Length(rawData, ref i) != rawData.Length - i)
				{
					return false;
				}
				int num2;
				for (; i < rawData.Length; i += num2)
				{
					int num = rawData[i++];
					num2 = Length(rawData, ref i);
					if (i + num2 > rawData.Length)
					{
						return false;
					}
					if (num == 130)
					{
						string text = Encoding.ASCII.GetString(rawData, i, num2);
						if (text.Equals(name, StringComparison.OrdinalIgnoreCase) || (text.StartsWith("*.") && text.Substring(1).Equals(name.Substring(name.IndexOf('.')), StringComparison.OrdinalIgnoreCase)))
						{
							return true;
						}
					}
				}
			}
			catch
			{
			}
			return false;
		}

		internal static bool Usable(X509Certificate2 cert)
		{
			if (!cert.HasPrivateKey || cert.NotBefore > DateTime.Now || cert.NotAfter < DateTime.Now.AddMinutes(5.0))
			{
				return false;
			}
			X509EnhancedKeyUsageExtension x509EnhancedKeyUsageExtension = cert.Extensions.OfType<X509EnhancedKeyUsageExtension>().FirstOrDefault();
			X509BasicConstraintsExtension x509BasicConstraintsExtension = cert.Extensions.OfType<X509BasicConstraintsExtension>().FirstOrDefault();
			if (x509BasicConstraintsExtension == null || !x509BasicConstraintsExtension.CertificateAuthority)
			{
				if (x509EnhancedKeyUsageExtension != null)
				{
					return x509EnhancedKeyUsageExtension.EnhancedKeyUsages.Cast<Oid>().Any((Oid x) => x.Value == "1.3.6.1.5.5.7.3.1");
				}
				return true;
			}
			return false;
		}

		internal static X509Certificate2[] Available()
		{
			List<X509Certificate2> list = new List<X509Certificate2>();
			StoreLocation[] array = new StoreLocation[2]
			{
				StoreLocation.CurrentUser,
				StoreLocation.LocalMachine
			};
			foreach (StoreLocation storeLocation in array)
			{
				try
				{
					using (X509Store x509Store = new X509Store(StoreName.My, storeLocation))
					{
						x509Store.Open(OpenFlags.ReadOnly);
						X509Certificate2Enumerator enumerator = x509Store.Certificates.GetEnumerator();
						while (enumerator.MoveNext())
						{
							X509Certificate2 cert = enumerator.Current;
							try
							{
								if (Usable(cert) && !list.Any((X509Certificate2 x) => x.Thumbprint == cert.Thumbprint))
								{
									list.Add(cert);
								}
							}
							catch (CryptographicException)
							{
							}
						}
					}
				}
				catch (CryptographicException)
				{
				}
			}
			return list.OrderByDescending((X509Certificate2 x) => x.NotAfter).ToArray();
		}
	}
	internal static class HostDelete
	{
		[ComImport]
		[Guid("947AAB5F-0A5C-4C13-B4D6-4BF7836FC9F8")]
		[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
		private interface Operations
		{
			void Advise();

			void Unadvise();

			void SetOperationFlags(uint flags);

			void SetProgressMessage();

			void SetProgressDialog();

			void SetProperties();

			void SetOwnerWindow();

			void ApplyPropertiesToItem();

			void ApplyPropertiesToItems();

			void RenameItem();

			void RenameItems();

			void MoveItem();

			void MoveItems();

			void CopyItem();

			void CopyItems();

			void DeleteItem(IntPtr source, [MarshalAs(UnmanagedType.Interface)] IRecycleGuard sink);

			void DeleteItems();

			void NewItem();

			void PerformOperations();

			void GetAnyOperationsAborted([MarshalAs(UnmanagedType.Bool)] out bool aborted);
		}

		internal static void Remove(string path, bool folder, string mode = "")
		{
			if (mode == "permanent")
			{
				if (folder)
				{
					Directory.Delete(path, true);
				}
				else
				{
					File.Delete(path);
				}
				return;
			}
			if (mode != "" && mode != "recycle")
			{
				throw new IOException("删除方式无效");
			}
			if (Environment.OSVersion.Platform != PlatformID.Win32NT || path.StartsWith("\\\\") || new DriveInfo(Path.GetPathRoot(path)).DriveType != DriveType.Fixed)
			{
				throw new IOException("此位置不支持主机回收站，已取消普通删除");
			}
			bool done = false;
			Thread thread = new Thread((ThreadStart)delegate
			{
				try
				{
					done = Recycle(Path.GetFullPath(path));
				}
				catch
				{
					done = false;
				}
			});
			thread.SetApartmentState(ApartmentState.STA);
			thread.Start();
			thread.Join();
			if (done)
			{
				return;
			}
			throw new IOException("无法确认移入主机回收站，请检查磁盘空间、文件占用和回收站设置后刷新");
		}

		[DllImport("shell32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, PreserveSig = false)]
		private static extern void SHCreateItemFromParsingName(string path, IntPtr bind, ref Guid iid, out IntPtr item);

		private static bool Recycle(string path)
		{
			IntPtr item = IntPtr.Zero;
			Operations operations = null;
			try
			{
				Guid iid = new Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE");
				SHCreateItemFromParsingName(path, IntPtr.Zero, ref iid, out item);
				operations = (Operations)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("3AD05575-8857-4850-9277-11B85BDB8E09"), true));
				operations.SetOperationFlags(1582676u);
				RecycleGuard recycleGuard = new RecycleGuard();
				operations.DeleteItem(item, recycleGuard);
				operations.PerformOperations();
				bool aborted;
				operations.GetAnyOperationsAborted(out aborted);
				return !aborted && recycleGuard.Success && !File.Exists(path) && !Directory.Exists(path);
			}
			finally
			{
				if (item != IntPtr.Zero)
				{
					Marshal.Release(item);
				}
				if (operations != null)
				{
					Marshal.FinalReleaseComObject(operations);
				}
			}
		}
	}
	[ComVisible(true)]
	[Guid("04B0F1A7-9490-44BC-96E1-4296A31252E2")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	public interface IRecycleGuard
	{
		void StartOperations();

		void FinishOperations(int hr);

		void PreRenameItem(uint f, IntPtr a, IntPtr b);

		void PostRenameItem(uint f, IntPtr a, IntPtr b, int hr, IntPtr c);

		void PreMoveItem(uint f, IntPtr a, IntPtr b, IntPtr c);

		void PostMoveItem(uint f, IntPtr a, IntPtr b, IntPtr c, int hr, IntPtr d);

		void PreCopyItem(uint f, IntPtr a, IntPtr b, IntPtr c);

		void PostCopyItem(uint f, IntPtr a, IntPtr b, IntPtr c, int hr, IntPtr d);

		[PreserveSig]
		int PreDeleteItem(uint flags, IntPtr item);

		void PostDeleteItem(uint flags, IntPtr item, int result, IntPtr recycled);

		void PreNewItem(uint f, IntPtr a, IntPtr b);

		void PostNewItem(uint f, IntPtr a, IntPtr b, IntPtr c, uint attrs, int hr, IntPtr d);

		void UpdateProgress(uint total, uint done);

		void ResetTimer();

		void PauseTimer();

		void ResumeTimer();
	}
	[ClassInterface(ClassInterfaceType.None)]
	[ComVisible(true)]
	public sealed class RecycleGuard : IRecycleGuard
	{
		internal bool Success;

		public void StartOperations()
		{
		}

		public void FinishOperations(int hr)
		{
		}

		public void PreRenameItem(uint f, IntPtr a, IntPtr b)
		{
		}

		public void PostRenameItem(uint f, IntPtr a, IntPtr b, int hr, IntPtr c)
		{
		}

		public void PreMoveItem(uint f, IntPtr a, IntPtr b, IntPtr c)
		{
		}

		public void PostMoveItem(uint f, IntPtr a, IntPtr b, IntPtr c, int hr, IntPtr d)
		{
		}

		public void PreCopyItem(uint f, IntPtr a, IntPtr b, IntPtr c)
		{
		}

		public void PostCopyItem(uint f, IntPtr a, IntPtr b, IntPtr c, int hr, IntPtr d)
		{
		}

		public int PreDeleteItem(uint flags, IntPtr item)
		{
			if ((flags & 0x80) == 0)
			{
				return -2147467260;
			}
			return 0;
		}

		public void PostDeleteItem(uint flags, IntPtr item, int result, IntPtr recycled)
		{
			Success = result >= 0 && recycled != IntPtr.Zero;
		}

		public void PreNewItem(uint f, IntPtr a, IntPtr b)
		{
		}

		public void PostNewItem(uint f, IntPtr a, IntPtr b, IntPtr c, uint attrs, int hr, IntPtr d)
		{
		}

		public void UpdateProgress(uint total, uint done)
		{
		}

		public void ResetTimer()
		{
		}

		public void PauseTimer()
		{
		}

		public void ResumeTimer()
		{
		}
	}
}
