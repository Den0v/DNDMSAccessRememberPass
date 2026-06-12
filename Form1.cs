using System;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace DNDMSAccessRememberPass
{
    public partial class Form1 : Form
    {
        private TextBox txtGet;
        private Button cmdGet;
        private Button cmdExit;
        private OpenFileDialog openFileDialog;

        private string filePath = "";

        public Form1()
        {
            InitializeComponent();
            this.txtGet = new TextBox();
            this.cmdGet = new Button();
            this.cmdExit = new Button();
            this.openFileDialog = new OpenFileDialog();
            this.SuspendLayout();

            // txtGet
            this.txtGet.BackColor = System.Drawing.SystemColors.ControlLight;
            this.txtGet.Font = new System.Drawing.Font("Tahoma", 8.25F);
            this.txtGet.ForeColor = System.Drawing.Color.Black;
            this.txtGet.Location = new System.Drawing.Point(12, 12);
            this.txtGet.Multiline = true;
            this.txtGet.Name = "txtGet";
            this.txtGet.ReadOnly = true;
            this.txtGet.Size = new System.Drawing.Size(410, 135);
            this.txtGet.TabIndex = 1;
            this.txtGet.Text = "";

            // cmdGet
            this.cmdGet.Font = new System.Drawing.Font("Tahoma", 8.25F);
            this.cmdGet.Location = new System.Drawing.Point(12, 156);
            this.cmdGet.Name = "cmdGet";
            this.cmdGet.Size = new System.Drawing.Size(145, 38);
            this.cmdGet.TabIndex = 0;
            this.cmdGet.Text = "Get Password";
            this.cmdGet.UseVisualStyleBackColor = true;
            this.cmdGet.Click += new EventHandler(this.cmdGet_Click);

            // cmdExit
            this.cmdExit.Font = new System.Drawing.Font("Tahoma", 8.25F);
            this.cmdExit.Location = new System.Drawing.Point(168, 156);
            this.cmdExit.Name = "cmdExit";
            this.cmdExit.Size = new System.Drawing.Size(145, 38);
            this.cmdExit.TabIndex = 2;
            this.cmdExit.Text = "Exit";
            this.cmdExit.UseVisualStyleBackColor = true;
            this.cmdExit.Click += new EventHandler(this.cmdExit_Click);

            // openFileDialog
            this.openFileDialog.Filter = "Microsoft Access Files (*.mdb)|*.mdb|All Files (*.*)|*.*";
            this.openFileDialog.Title = "DND MS Access 2000-2003 password restore";

            // frmAccessPassView
            this.ClientSize = new System.Drawing.Size(434, 208);
            this.Controls.Add(this.txtGet);
            this.Controls.Add(this.cmdGet);
            this.Controls.Add(this.cmdExit);
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Text = "DND MS Access 2000-2003 password restore";
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        private void cmdExit_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }

        private void cmdGet_Click(object sender, EventArgs e)
        {
            if (openFileDialog.ShowDialog() == DialogResult.OK)
            {
                filePath = openFileDialog.FileName;
                string pass = GetPassword(filePath);
                txtGet.Text = "\r\nFilename: " + filePath + Environment.NewLine +
                              "The Password is:" + Environment.NewLine + pass;
            }
        }



        public string GetPassword(string filePath)
        {
            // Массив констант для декодирования Access 2000
            int[] access2000Decode = new int[]
            {
        0x6ABA, 0x37EC, 0xD561, 0xFA9C, 0xCFFA,
        0xE628, 0x272F, 0x608A, 0x0568, 0x367B,
        0xE3C9, 0xB1DF, 0x654B, 0x4313, 0x3EF3,
        0x33B1, 0xF008, 0x5B79, 0x24AE, 0x2A7C
            };

            if (string.IsNullOrEmpty(filePath))
            {
                return "No file Selected";
            }

            try
            {
                int[] retXPwd = new int[18];
                int mgCode = 0;

                using (FileStream fs = new FileStream(filePath, FileMode.Open, FileAccess.Read))
                {
                    using (BinaryReader br = new BinaryReader(fs))
                    {
                        // Смещение 66 байт 
                        fs.Seek(66, SeekOrigin.Begin);
                        for (int i = 0; i < 18; i++)
                        {
                            retXPwd[i] = br.ReadUInt16(); // Читаем как беззнаковое 2-байтовое число
                        }

                        // Смещение 102 байта 
                        fs.Seek(102, SeekOrigin.Begin);
                        mgCode = br.ReadUInt16();
                    }
                }

                mgCode ^= access2000Decode[18];

                Encoding ansiEncoding = Encoding.GetEncoding(1252); 

                StringBuilder str2000 = new StringBuilder();

                for (int bCnt = 0; bCnt <= 17; bCnt++)
                {
                    int wkCode = retXPwd[bCnt] ^ access2000Decode[bCnt];
                    int finalCharCode = 0;

                    if (wkCode < 256)
                    {
                        finalCharCode = wkCode;
                    }
                    else
                    {
                        finalCharCode = wkCode ^ mgCode;
                    }

                    // Защита от null-символов в конце незаполненного пароля
                    if ((finalCharCode & 0xFF) == 0 && (finalCharCode >> 8) == 0)
                        break;

                    // Преобразуем полученный массив байт в символ по правилам ANSI
                    byte[] bytes = new byte[] { (byte)(finalCharCode & 0xFF) };
                    str2000.Append(ansiEncoding.GetString(bytes));
                }

                return str2000.ToString();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error with opening file: {ex.Message}");
                return string.Empty;
            }
        }
    }
}

