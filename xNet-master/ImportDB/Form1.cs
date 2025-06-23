using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using NewLife.Reflection;
using XCode; 
namespace ImportDB
{
    public partial class Form1 : Form
    {
        public Form1()
        {
            InitializeComponent();
        }

        private void button1_Click(object sender, EventArgs e)
        {

        }

        private void Import(string tbName, string filePath)
        {
            var lines = File.ReadLines(filePath).ToList();
            if (!lines.Any()) return;
            var t = Type.GetType("yikaPoJie.Yika.Entity." + tbName);
            var columns = t.BaseType.GetProperties().Where(o => o.CustomAttributes.ToList().Exists(x => x.AttributeType == typeof(DataObjectFieldAttribute))).Select(o => o.Name).ToArray();
            var props = t.BaseType.GetProperties();
            for (int i = 1; i < lines.Count(); i++)
            {
                var ins = Activator.CreateInstance(t);
                var entity = ins as EntityBase;
                var arr = lines[i].Split(',');
                if (arr.Length != columns.Length) continue;
                for (int j = 0; j < columns.Length; j++)
                {

                    ins.SetValue(columns[j], arr[j]);
                }
                entity.SaveWithoutValid();
            }
        }
    }
}
