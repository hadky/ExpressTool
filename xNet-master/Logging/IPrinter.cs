namespace xNet.Logging
{
    /// <summary>
    /// 打印日志者
    /// </summary>
    public interface IPrinter
    {

        /// <summary>
        /// 输出日志
        /// </summary>
        /// <param name="msg"></param>
        void PrintLine(string msg);
    }
}
