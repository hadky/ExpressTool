using System;

namespace xNet.Models
{
    /// <summary>
    ///     软件项目
    /// </summary>
    [Serializable]
    public class Project
    {
        public long Id { get; set; }

        /// <summary>
        ///     表示名字
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        ///     dll名字
        /// </summary>
        public string HelpName { get; set; }

        /// <summary>
        ///     中文名称
        /// </summary>
        public string Title { get; set; }

        /// <summary>
        ///     项目描述
        /// </summary>
        public string Description { get; set; }
    }
}