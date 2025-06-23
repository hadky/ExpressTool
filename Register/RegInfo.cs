namespace Register
{
    /// <summary>
    /// 注册基础信息类
    /// 包含组织机构的基本注册信息
    /// </summary>
    public class RegBaseInfo
    {
        /// <summary>
        /// 组织机构代码/统一社会信用代码
        /// 用于唯一标识一个组织机构
        /// </summary>
        public string OrganizationCode { get; set; }

        /// <summary>
        /// 组织机构名称
        /// 机构的正式注册名称
        /// </summary>
        public string OrganizationName { get; set; }

        /// <summary>
        /// 设备机器码/硬件指纹
        /// 用于绑定授权的设备标识
        /// </summary>
        public string MachineCode { get; set; }

        /// <summary>
        /// 授权到期日期
        /// 格式建议：yyyy-MM-dd
        /// </summary>
        public string ExpiryDate { get; set; }
    }

    /// <summary>
    /// 完整注册信息类
    /// 包含基础信息和数字签名
    /// </summary>
    public class RegInfo
    {
        /// <summary>
        /// 注册基础信息
        /// 包含组织机构代码、名称等基本信息
        /// </summary>
        public RegBaseInfo RegBase { get; set; }

        /// <summary>
        /// 数字签名
        /// 用于验证注册信息的完整性和真实性
        /// 通常是对RegBase的哈希值进行加密后的结果
        /// </summary>
        public string Signature { get; set; }
    }
}