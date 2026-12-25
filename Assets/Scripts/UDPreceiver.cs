using UnityEngine;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

public class UDPReceiver : MonoBehaviour
{
    Thread receiveThread;
    UdpClient client;
    public int port = 5005;

    // 引用你的环境控制脚本
    public Environment_control envCtrl;
    private float lastReceivedIndex = 0.5f;

    void Start()
    {
        // 开启多线程接收，防止数据传输卡住 Unity 主线程
        receiveThread = new Thread(new ThreadStart(ReceiveData));
        receiveThread.IsBackground = true;
        receiveThread.Start();
    }

    private void ReceiveData()
    {
        client = new UdpClient(port);
        while (true)
        {
            try
            {
                IPEndPoint anyIP = new IPEndPoint(IPAddress.Any, 0);
                byte[] data = client.Receive(ref anyIP);
                string text = Encoding.UTF8.GetString(data);

                if (float.TryParse(text, out float result))
                {
                    lastReceivedIndex = result;
                }
            }
            catch (System.Exception e) { Debug.LogWarning(e.ToString()); }
        }
    }

    void Update()
    {
        // 将接收到的值实时赋给环境控制脚本的 emotionalIndex
        if (envCtrl != null)
        {
            envCtrl.emotionalIndex = lastReceivedIndex;
        }
    }

    void OnApplicationQuit()
    {
        if (receiveThread != null) receiveThread.Abort();
        if (client != null) client.Close();
    }
}