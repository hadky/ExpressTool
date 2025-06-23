
namespace ExpressTools
{
    partial class FrmData
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.groupBox5 = new System.Windows.Forms.GroupBox();
            this.dataGridView1 = new System.Windows.Forms.DataGridView();
            this.BtnQuery = new System.Windows.Forms.Button();
            this.button1 = new System.Windows.Forms.Button();
            this.txtFilter = new System.Windows.Forms.TextBox();
            this.button2 = new System.Windows.Forms.Button();
            this.label1 = new System.Windows.Forms.Label();
            this.txtFilter1 = new System.Windows.Forms.TextBox();
            this.label2 = new System.Windows.Forms.Label();
            this._pagination = new ExpressTools.PaginationControl();
            this.label3 = new System.Windows.Forms.Label();
            this.monthOnlyDateTimePicker1 = new MonthOnlyDateTimePicker();
            this.groupBox5.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dataGridView1)).BeginInit();
            this.SuspendLayout();
            // 
            // groupBox5
            // 
            this.groupBox5.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.groupBox5.Controls.Add(this.dataGridView1);
            this.groupBox5.Location = new System.Drawing.Point(5, 51);
            this.groupBox5.Name = "groupBox5";
            this.groupBox5.Size = new System.Drawing.Size(1147, 466);
            this.groupBox5.TabIndex = 3;
            this.groupBox5.TabStop = false;
            this.groupBox5.Text = "已发件信息列表";
            // 
            // dataGridView1
            // 
            this.dataGridView1.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dataGridView1.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dataGridView1.Location = new System.Drawing.Point(3, 17);
            this.dataGridView1.Name = "dataGridView1";
            this.dataGridView1.RowTemplate.Height = 23;
            this.dataGridView1.Size = new System.Drawing.Size(1141, 446);
            this.dataGridView1.TabIndex = 2;
            // 
            // BtnQuery
            // 
            this.BtnQuery.Location = new System.Drawing.Point(1056, 0);
            this.BtnQuery.Name = "BtnQuery";
            this.BtnQuery.Size = new System.Drawing.Size(96, 26);
            this.BtnQuery.TabIndex = 4;
            this.BtnQuery.Text = "导入虚拟数据";
            this.BtnQuery.UseVisualStyleBackColor = true;
            this.BtnQuery.Click += new System.EventHandler(this.BtnQuery_Click);
            // 
            // button1
            // 
            this.button1.Location = new System.Drawing.Point(699, 2);
            this.button1.Name = "button1";
            this.button1.Size = new System.Drawing.Size(96, 43);
            this.button1.TabIndex = 5;
            this.button1.Text = "导入Excel记录";
            this.button1.UseVisualStyleBackColor = true;
            this.button1.Click += new System.EventHandler(this.button1_Click);
            // 
            // txtFilter
            // 
            this.txtFilter.Location = new System.Drawing.Point(44, 15);
            this.txtFilter.Name = "txtFilter";
            this.txtFilter.Size = new System.Drawing.Size(135, 21);
            this.txtFilter.TabIndex = 7;
            this.txtFilter.TextChanged += new System.EventHandler(this.txtFilter_TextChanged);
            // 
            // button2
            // 
            this.button2.Location = new System.Drawing.Point(1056, 32);
            this.button2.Name = "button2";
            this.button2.Size = new System.Drawing.Size(96, 26);
            this.button2.TabIndex = 8;
            this.button2.Text = "删除所有";
            this.button2.UseVisualStyleBackColor = true;
            this.button2.Click += new System.EventHandler(this.button2_Click);
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Location = new System.Drawing.Point(3, 19);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(35, 12);
            this.label1.TabIndex = 9;
            this.label1.Text = "省/市";
            // 
            // txtFilter1
            // 
            this.txtFilter1.Location = new System.Drawing.Point(328, 15);
            this.txtFilter1.Name = "txtFilter1";
            this.txtFilter1.Size = new System.Drawing.Size(256, 21);
            this.txtFilter1.TabIndex = 10;
            this.txtFilter1.TextChanged += new System.EventHandler(this.txtFilter_TextChanged);
            // 
            // label2
            // 
            this.label2.AutoSize = true;
            this.label2.Location = new System.Drawing.Point(185, 18);
            this.label2.Name = "label2";
            this.label2.Size = new System.Drawing.Size(137, 12);
            this.label2.TabIndex = 9;
            this.label2.Text = "快递单号/产品查询/其它";
            // 
            // _pagination
            // 
            this._pagination.BackColor = System.Drawing.SystemColors.Control;
            this._pagination.Dock = System.Windows.Forms.DockStyle.Bottom;
            this._pagination.Location = new System.Drawing.Point(0, 516);
            this._pagination.Name = "_pagination";
            this._pagination.PageSize = 100;
            this._pagination.Size = new System.Drawing.Size(1157, 31);
            this._pagination.TabIndex = 6;
            // 
            // label3
            // 
            this.label3.AutoSize = true;
            this.label3.Location = new System.Drawing.Point(827, 7);
            this.label3.Name = "label3";
            this.label3.Size = new System.Drawing.Size(209, 36);
            this.label3.TabIndex = 11;
            this.label3.Text = " 需要导三类表格\r\n[销售出库单]/[快递批量查询]\r\n[对账单]快递对账单后也可以自动更新";
            // 
            // monthOnlyDateTimePicker1
            // 
            this.monthOnlyDateTimePicker1.CustomFormat = "yyyy-MM";
            this.monthOnlyDateTimePicker1.Format = System.Windows.Forms.DateTimePickerFormat.Custom;
            this.monthOnlyDateTimePicker1.Location = new System.Drawing.Point(590, 15);
            this.monthOnlyDateTimePicker1.Name = "monthOnlyDateTimePicker1";
            this.monthOnlyDateTimePicker1.Size = new System.Drawing.Size(89, 21);
            this.monthOnlyDateTimePicker1.TabIndex = 12;
            // 
            // FrmData
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 12F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1157, 547);
            this.Controls.Add(this.monthOnlyDateTimePicker1);
            this.Controls.Add(this.label3);
            this.Controls.Add(this.txtFilter1);
            this.Controls.Add(this.label2);
            this.Controls.Add(this.label1);
            this.Controls.Add(this.button2);
            this.Controls.Add(this.txtFilter);
            this.Controls.Add(this._pagination);
            this.Controls.Add(this.button1);
            this.Controls.Add(this.BtnQuery);
            this.Controls.Add(this.groupBox5);
            this.Name = "FrmData";
            this.Text = "快递信息列表";
            this.Load += new System.EventHandler(this.FrmData_Load);
            this.groupBox5.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dataGridView1)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.GroupBox groupBox5;
        private System.Windows.Forms.DataGridView dataGridView1;
        private System.Windows.Forms.Button BtnQuery;
        private System.Windows.Forms.Button button1;
        private PaginationControl _pagination;
        private System.Windows.Forms.TextBox txtFilter;
        private System.Windows.Forms.Button button2;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.TextBox txtFilter1;
        private System.Windows.Forms.Label label2;
        private System.Windows.Forms.Label label3;
        private MonthOnlyDateTimePicker monthOnlyDateTimePicker1;
    }
}