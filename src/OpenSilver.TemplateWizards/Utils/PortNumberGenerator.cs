using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;

namespace OpenSilver.TemplateWizards.Utils
{
    internal sealed class PortNumberGenerator
    {
        private const int LowPortDefault = 1024;
        private const int HighPortDefault = 65535;

        // sources of unsafe ports:
        //   * chrome:  https://chromium.googlesource.com/chromium/src.git/+/refs/heads/master/net/base/port_util.cc#27
        //   * firefox: https://www-archive.mozilla.org/projects/netlib/portbanning#portlist
        //   * safari:  https://github.com/WebKit/WebKit/blob/42f5a93823a7f087a800cd65c6bc0551dbeb55d3/Source/WTF/wtf/URL.cpp#L969
        private static readonly HashSet<int> UnsafePorts = new HashSet<int>()
        {
            1719, // H323 (RAS)
            1720, // H323 (Q931)
            1723, // H323 (H245)
            2049, // NFS
            3659, // apple-sasl / PasswordServer [Apple addition]
            4045, // lockd
            4190, // ManageSieve [Apple addition]
            5060, // SIP
            5061, // SIPS
            6000, // X11
            6566, // SANE
            6665, // Alternate IRC [Apple addition]
            6666, // Alternate IRC [Apple addition]
            6667, // Standard IRC [Apple addition]
            6668, // Alternate IRC [Apple addition]
            6669, // Alternate IRC [Apple addition]
            6679, // Alternate IRC SSL [Apple addition]
            6697, // IRC+SSL [Apple addition]
            10080, // amanda
        };

        private readonly HashSet<int> _unavailablePorts = new HashSet<int>();
        private readonly Random _random = new Random();

        public int AllocatePort(int low, int high, int fallback)
        {
            low = Math.Max(low, LowPortDefault);
            high = Math.Min(high, HighPortDefault);

            if (low > high)
            {
                low = LowPortDefault;
                high = HighPortDefault;
            }

            int start = _random.Next(low, high + 1);

            for (int port = start; port <= high; port++)
            {
                if (IsPortAvailable(port))
                {
                    return port;
                }
            }

            for (int port = low; port < start; port++)
            {
                if (IsPortAvailable(port))
                {
                    return port;
                }
            }

            return fallback;
        }

        private bool IsPortAvailable(int testPort)
        {
            if (UnsafePorts.Contains(testPort))
            {
                return false;
            }

            if (!_unavailablePorts.Add(testPort))
            {
                return false;
            }

            Socket testSocket = null;

            try
            {
                if (Socket.OSSupportsIPv4)
                {
                    testSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                }
                else if (Socket.OSSupportsIPv6)
                {
                    testSocket = new Socket(AddressFamily.InterNetworkV6, SocketType.Stream, ProtocolType.Tcp);
                }

                if (testSocket is null)
                {
                    return false;
                }

                IPEndPoint endPoint = new IPEndPoint(testSocket.AddressFamily == AddressFamily.InterNetworkV6 ? IPAddress.IPv6Any : IPAddress.Any, testPort);
                testSocket.Bind(endPoint);
                return true;
            }
            catch
            {
                return false;
            }
            finally
            {
                testSocket?.Dispose();
            }
        }
    }
}
