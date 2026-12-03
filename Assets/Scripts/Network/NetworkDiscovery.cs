using System;
using System.Collections;
using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

public class NetworkDiscovery : MonoBehaviour
{
    [SerializeField] private string broadcastKey = "PoemDisplay";
    [SerializeField] private int broadcastPort = 47777;
    [SerializeField] private int gamePort = 47778;
    [SerializeField] private float broadcastInterval = 1f;
    [SerializeField] private float waitTime = 5f; // 客户端等待广播的时间

    private UdpClient listenClient;
    private UdpClient sendClient;
    private IPEndPoint broadcastEndPoint;
    private bool isSearching = false;
    private string receivedData;

    private void Start()
    {
        NetworkManager.Singleton.OnClientConnectedCallback +=  OnClientConnected;
        // 应用启动后，开始寻找已有服务器
        StartCoroutine(SearchForServer());
    }

    private IEnumerator SearchForServer()
    {
        isSearching = true;
        StartListeningForBroadcasts();

        float searchStartTime = Time.time;
        bool serverFound = false;

        // 等待一段时间，看是否能收到广播
        while (Time.time - searchStartTime < waitTime && !serverFound)
        {
            if (!string.IsNullOrEmpty(receivedData))
            {
                serverFound = true;
                //UIManager.Instance.CommenceLogOutput($"Server found at: {receivedData}");
                ConnectToServer(receivedData);
            }
            yield return null;
        }

        // 等待时间到，未发现服务器
        if (!serverFound)
        {
            //UIManager.Instance.CommenceLogOutput("No server found. Becoming host...");
            StartHost();
        }

        StopBroadcast();
        isSearching = false;
    }

    private void StartListeningForBroadcasts()
    {
        try
        {
            listenClient = new UdpClient(broadcastPort);
            listenClient.EnableBroadcast = true;

            IPEndPoint endPoint = new IPEndPoint(IPAddress.Any, broadcastPort);
            listenClient.BeginReceive(OnBroadcastReceived, endPoint);
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Error starting broadcast listener: {e}");
        }
    }

    private void OnBroadcastReceived(System.IAsyncResult result)
    {
        if (listenClient == null)
        {
            Debug.Log("udpclient lost");
            return;
        }

        try
        {
            IPEndPoint endPoint = result.AsyncState as IPEndPoint;
            byte[] bytes = listenClient.EndReceive(result, ref endPoint);
            string message = Encoding.UTF8.GetString(bytes);

            //Debug.Log(message);

            // 简单的校验：检查广播密钥
            if (message.StartsWith(broadcastKey))
            {
                // 提取服务器IP地址
                string serverIp = endPoint.Address.ToString();
                // 可以在这里解析更多数据，例如端口
                receivedData = serverIp;
            }

            // 继续监听下一条消息
            listenClient.BeginReceive(OnBroadcastReceived, endPoint);
        }
        catch (ObjectDisposedException)
        {
            // UdpClient已被关闭，忽略异常
            Debug.Log("???");
        }
    }

    private void ConnectToServer(string serverAddress)
    {
        // 停止广播监听
        StopBroadcast();

        // 获取NetworkManager的Transport并设置连接地址
        var transport = this.gameObject.GetComponent<UnityTransport>();
        if (transport != null)
        {
            transport.ConnectionData.Address = serverAddress.Trim();
            transport.ConnectionData.Port = (ushort)gamePort;
            // 设置Port，如果广播中包含端口信息，这里应使用广播中的端口
        }

        // 以客户端身份启动
        if (NetworkManager.Singleton.StartClient())
        {
            //UIManager.Instance.CommenceLogOutput($"Connecting to server at {serverAddress}...");
        }
        else
        {
            Debug.LogError("Failed to start client.");
        }
    }

    private void StartHost()
    {
        string serverAddress = "";
        foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (ni.OperationalStatus == OperationalStatus.Up &&
                ni.NetworkInterfaceType != NetworkInterfaceType.Loopback)
            {
                var ipProps = ni.GetIPProperties();
                foreach (var addr in ipProps.UnicastAddresses)
                {
                    if (addr.Address.AddressFamily == AddressFamily.InterNetwork)
                    {
                        Debug.Log($"网卡: {ni.Name} -> IP: {addr.Address}");
                        serverAddress = addr.Address.ToString();
                    }
                }
            }
        }

        // 获取NetworkManager的Transport并设置连接地址
        var transport = this.gameObject.GetComponent<UnityTransport>();
        if (transport != null)
        {
            transport.ConnectionData.Address = serverAddress;
            transport.ConnectionData.Port = (ushort)gamePort;
            // 设置Port，如果广播中包含端口信息，这里应使用广播中的端口
        }

        // 启动主机
        if (NetworkManager.Singleton.StartHost())
        {
            //UIManager.Instance.CommenceLogOutput("Host started successfully at " + serverAddress);
            // 主机开始定期发送广播
            StartCoroutine(StartBroadcasting());
        }
        else
        {
            Debug.LogError("Failed to start host.");
        }
    }

    private IEnumerator StartBroadcasting()
    {
        // 短暂延迟，确保主机已完全启动
        yield return new WaitForSeconds(1f);
        //UIManager.Instance.CommenceLogOutput("Start broadcasting.");

        while (true)
        {
            SendBroadcast();
            yield return new WaitForSeconds(broadcastInterval);
        }
    }

    private void SendBroadcast()
    {
        try
        {
            if(sendClient == null)
            {
                sendClient = new UdpClient();
                sendClient.EnableBroadcast = true;
            }
            // 设置广播终点
            broadcastEndPoint = new IPEndPoint(IPAddress.Broadcast, broadcastPort);
            // 组装广播数据，例如："MyGame:127.0.0.1:7777"
            string broadcastMessage = $"{broadcastKey}";
            byte[] bytes = Encoding.UTF8.GetBytes(broadcastMessage);
            sendClient.Send(bytes, bytes.Length, broadcastEndPoint);
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Error sending broadcast: {e}");
        }
    }

    private void StopBroadcast()
    {
        listenClient?.Close();
        listenClient = null;
    }

    private void OnDestroy()
    {
        sendClient?.Close();
        sendClient = null;
        listenClient?.Close();
        listenClient = null;
    }

    void OnClientConnected(ulong clientId)
    {
        //UIManager.Instance.CommenceLogOutput("Client connected: " + clientId.ToString());

        //StartCoroutine(SetMyAvatar());
    }

}
