using System;
using SocketLib;

namespace ScannerLib
{
    /// <summary>
    /// 扫码结果
    /// </summary>
    public class ScanResult
    {
        /// <summary>
        /// 是否成功
        /// </summary>
        public bool Success { get; set; }

        /// <summary>
        /// 扫描到的条码内容
        /// </summary>
        public string? Barcode { get; set; }

        /// <summary>
        /// 错误信息
        /// </summary>
        public string? Error { get; set; }

        /// <summary>
        /// 扫描耗时（毫秒）
        /// </summary>
        public long ElapsedMilliseconds { get; set; }
    }

    /// <summary>
    /// 扫码枪接口
    /// </summary>
    public interface IScanner : IDisposable
    {
        /// <summary>
        /// 是否已连接
        /// </summary>
        bool IsConnected { get; }

        /// <summary>
        /// 最后一次错误信息
        /// </summary>
        string? LastError { get; }

        /// <summary>
        /// 连接扫码枪
        /// </summary>
        /// <param name="ip">IP地址</param>
        /// <param name="port">端口号</param>
        /// <returns>是否连接成功</returns>
        bool Connect(string ip, int port);

        /// <summary>
        /// 断开连接
        /// </summary>
        void Disconnect();

        /// <summary>
        /// 触发扫描
        /// </summary>
        /// <param name="timeout">超时时间（毫秒）</param>
        /// <returns>扫描结果</returns>
        ScanResult Scan(int timeout = 5000);

        /// <summary>
        /// 发送指令
        /// </summary>
        /// <param name="command">指令内容</param>
        /// <param name="waitResponse">是否等待响应</param>
        /// <param name="timeout">超时时间</param>
        /// <returns>响应内容</returns>
        string? SendCommand(string command, bool waitResponse = true, int timeout = 5000);
    }

    /// <summary>
    /// 扫码枪基类
    /// </summary>
    public abstract class ScannerBase : IScanner
    {
        protected SocketHelper _socketHelper;

        /// <summary>
        /// 是否已连接
        /// </summary>
        public bool IsConnected => _socketHelper.IsConnected;

        /// <summary>
        /// 最后一次错误信息
        /// </summary>
        public string? LastError => _socketHelper.LastError;

        /// <summary>
        /// 触发扫描的指令
        /// </summary>
        protected abstract string TriggerCommand { get; }

        /// <summary>
        /// 停止扫描的指令
        /// </summary>
        protected abstract string StopCommand { get; }

        public ScannerBase()
        {
            _socketHelper = new SocketHelper();
        }

        public ScannerBase(string ip, int port, int timeout = 5000, int bufferSize = 1024)
        {
            _socketHelper = new SocketHelper(ip, port, timeout, bufferSize);
        }

        /// <summary>
        /// 连接扫码枪
        /// </summary>
        public virtual bool Connect(string ip, int port)
        {
            var (success, _) = _socketHelper.Connect(ip, port);
            return success;
        }

        /// <summary>
        /// 断开连接
        /// </summary>
        public virtual void Disconnect()
        {
            _socketHelper.Disconnect();
        }

        /// <summary>
        /// 触发扫描
        /// </summary>
        public abstract ScanResult Scan(int timeout = 5000);

        /// <summary>
        /// 发送指令
        /// </summary>
        public virtual string? SendCommand(string command, bool waitResponse = true, int timeout = 5000)
        {
            bool success = _socketHelper.GetServerReceive(
                command,
                timeout,
                null,
                waitResponse,
                out string? response
            );

            return success ? response : null;
        }

        /// <summary>
        /// 解析条码（子类可重写以处理特殊格式）
        /// </summary>
        protected virtual string? ParseBarcode(string? rawResponse)
        {
            return rawResponse?.Trim();
        }

        /// <summary>
        /// 释放资源
        /// </summary>
        public virtual void Dispose()
        {
            _socketHelper.Dispose();
            GC.SuppressFinalize(this);
        }
    }
}
