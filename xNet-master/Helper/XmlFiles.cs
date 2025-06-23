using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Xml;

namespace xNet.Helper
{
    public class XmlFiles : XmlDocument
    {
        private string _xmlFileName;

        public string XmlFileName
        {
            get
            {
                return this._xmlFileName;
            }
            set
            {
                this._xmlFileName = value;
            }
        }

        public XmlFiles(string xmlFile)
        {
            this.XmlFileName = xmlFile;
            this.Load(xmlFile);
        }

        public XmlNode FindNode(string xPath)
        {
            return base.SelectSingleNode(xPath);
        }

        public string GetNodeValue(string xPath)
        {
            XmlNode xmlNode = base.SelectSingleNode(xPath);
            return xmlNode.InnerText;
        }

        public XmlNodeList GetNodeList(string xPath)
        {
            return base.SelectSingleNode(xPath).ChildNodes;
        }
    }
}
