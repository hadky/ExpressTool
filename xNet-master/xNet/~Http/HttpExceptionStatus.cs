
namespace xNet
{
    /// <summary>
    /// Http错误枚举
    /// </summary>
    public enum HttpExceptionStatus
    { 
        Other, 
        ProtocolError, 
        ConnectFailure, 
        SendFailure, 
        ReceiveFailure
    }
}