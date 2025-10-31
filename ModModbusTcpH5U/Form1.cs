using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ModModbusTcpH5U
{
    public partial class Form1 : Form
    {
        public Form1()
        {
            InitializeComponent();
        }

        private void btn_Connect_Click(object sender, EventArgs e)
        {
            try
            {
                if (Port.Text != "")
                {
                    bool result = Hdl.Open(Port.Text);

                    if (result == true)
                    {
                        MessageBox.Show("连接成功");
                        Port.Enabled = false;
                    }
                    else
                        MessageBox.Show("连接失败");
                }
                else
                {
                    MessageBox.Show("请选择站号");
                }
            }
            catch { MessageBox.Show("连接异常"); }
            uiLight1.State = Hdl.clientsDic[Port.Text.Trim()].Item1.IsConnected ? Sunny.UI.UILightState.On : Sunny.UI.UILightState.Off;
            Port.Enabled = !(uiLight1.State == Sunny.UI.UILightState.On);
            btn_Connect.Enabled = !(uiLight1.State == Sunny.UI.UILightState.On);
            btn_Disconnect.Enabled = (uiLight1.State == Sunny.UI.UILightState.On);
        }

        private void SetBit_Click(object sender, EventArgs e)
        {
            if (ifVal())
            {
                try
                {
                    Hdl.SetBit(Port.Text + "-" + Addr.Text, val.Text);
                }
                catch
                {
                    MessageBox.Show("请检查输入是否正确?");
                }
            }
            else
            {
                MessageBox.Show("请输入站号,地址,值!");
            }
        }
        bool ifVal(bool isSet = true)
        {
            if (Port.Text == "")
            {
                MessageBox.Show("请选择站号");
                return false;
            }
            if (Addr.Text == "")
            {
                MessageBox.Show("请输入地址");
                return false;
            }
            if (!Addr.Text.Contains("D"))
            {
                MessageBox.Show("请输入D区地址");
                return false;
            }
            if (isSet && val.Text == "")
            {
                MessageBox.Show("请输入值");
                return false;
            }
            return true;
        }


        private void btn_Disconnect_Click(object sender, EventArgs e)
        {
            try
            {
                if (Port.Text != "")
                {
                    bool result = Hdl.Close(Port.Text);

                    if (result == true)
                        MessageBox.Show("关闭成功");
                    else
                        MessageBox.Show("关闭失败");
                }
                else
                {
                    MessageBox.Show("请选择站号");
                }
                Port.Enabled = true;
            }
            catch { MessageBox.Show("关闭异常"); }
            uiLight1.State = Hdl.clientsDic[Port.Text.Trim()].Item1.IsConnected ? Sunny.UI.UILightState.On : Sunny.UI.UILightState.Off;
            Port.Enabled = !(uiLight1.State == Sunny.UI.UILightState.On);
            btn_Connect.Enabled = !(uiLight1.State == Sunny.UI.UILightState.On);
            btn_Disconnect.Enabled = (uiLight1.State == Sunny.UI.UILightState.On);
        }

        private void GetBit_Click(object sender, EventArgs e)
        {
            if (ifVal(false))
            {
                try
                {
                    string va = "";
                    Hdl.GetBit(Port.Text + "-" + Addr.Text, ref va);
                    val.Text = va;
                }
                catch
                {
                    MessageBox.Show("请检查输入是否正确?");
                }
            }
            else
            {
                MessageBox.Show("请输入站号,地址!");
            }
        }

        private void SetShort_Click(object sender, EventArgs e)
        {
            if (ifVal())
            {
                try
                {
                    Hdl.SetShort(Port.Text + "-" + Addr.Text, val.Text);
                }
                catch
                {
                    MessageBox.Show("请检查输入是否正确?");
                }
            }
            else
            {
                MessageBox.Show("请输入站号,地址,值!");
            }
        }

        private void GetShort_Click(object sender, EventArgs e)
        {
            if (ifVal(false))
            {
                try
                {
                    string va = "";
                    Hdl.GetShort(Port.Text + "-" + Addr.Text, ref va);
                    val.Text = va;
                }
                catch
                {
                    MessageBox.Show("请检查输入是否正确?");
                }
            }
            else
            {
                MessageBox.Show("请输入站号,地址!");
            }
        }

        private void SetInt_Click(object sender, EventArgs e)
        {
            if (ifVal())
            {
                try
                {
                    Hdl.SetInt(Port.Text + "-" + Addr.Text, val.Text);
                }
                catch
                {
                    MessageBox.Show("请检查输入是否正确?");
                }
            }
            else
            {
                MessageBox.Show("请输入站号,地址,值!");
            }
        }

        private void GetInt_Click(object sender, EventArgs e)
        {
            if (ifVal(false))
            {
                try
                {
                    string va = "";
                    Hdl.GetInt(Port.Text + "-" + Addr.Text, ref va);
                    val.Text = va;
                }
                catch
                {
                    MessageBox.Show("请检查输入是否正确?");
                }
            }
            else
            {
                MessageBox.Show("请输入站号,地址!");
            }
        }

        private void SetFloat_Click(object sender, EventArgs e)
        {
            if (ifVal())
            {
                try
                {
                    Hdl.SetFloat(Port.Text + "-" + Addr.Text, val.Text);
                }
                catch
                {
                    MessageBox.Show("请检查输入是否正确?");
                }
            }
            else
            {
                MessageBox.Show("请输入站号,地址,值!");
            }
        }

        private void GetFloat_Click(object sender, EventArgs e)
        {
            if (ifVal(false))
            {
                try
                {
                    string va = "";
                    Hdl.GetFloat(Port.Text + "-" + Addr.Text, ref va);
                    val.Text = va;
                }
                catch
                {
                    MessageBox.Show("请检查输入是否正确?");
                }
            }
            else
            {
                MessageBox.Show("请输入站号,地址!");
            }
        }

        private void SetString_Click(object sender, EventArgs e)
        {
            if (ifVal(false))
            {
                try
                {
                    //string va = "";
                    Hdl.SetString(Port.Text + "-" + Addr.Text, textBox1.Text.Trim(), val.Text);
                    //val.Text = va;
                }
                catch
                {
                    MessageBox.Show("请检查输入是否正确?");
                }
            }
        }

        private void GetString_Click(object sender, EventArgs e)
        {
            if (ifVal(false))
            {
                try
                {
                    string va = "";
                    Hdl.GetString(Port.Text + "-" + Addr.Text, textBox1.Text, ref va);
                    val.Text = va;
                }
                catch
                {
                    MessageBox.Show("请检查输入是否正确?");
                }
            }
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            Hdl.Init();
            Port.Items.Clear();
            Hdl.clientsDic.Keys.ToList().ForEach(t => Port.Items.Add(t));
            if (Port.Items.Count > 0)
            {
                Port.SelectedIndex = 0;
                lbl_Address.Text = Hdl.clientsDic[Port.Text.Trim()].Item1.IpAddress;
                lbl_Port.Text = Hdl.clientsDic[Port.Text.Trim()].Item1.Port.ToString();
                uiLight1.State = Hdl.clientsDic[Port.Text.Trim()].Item1.IsConnected ? Sunny.UI.UILightState.On : Sunny.UI.UILightState.Off;
                Port.Enabled = !(uiLight1.State == Sunny.UI.UILightState.On);
                btn_Connect.Enabled = !(uiLight1.State == Sunny.UI.UILightState.On);
                btn_Disconnect.Enabled = (uiLight1.State == Sunny.UI.UILightState.On);
            }
        }

        private void Form1_FormClosed(object sender, FormClosedEventArgs e)
        {
            Hdl.CloseFun();
        }
        int test1 = int.MinValue;
        short test2 = short.MinValue;
        float test3 = float.MinValue;
        string test4 = "a";
        private void timer1_Tick(object sender, EventArgs e)
        {
            if (test1<int.MaxValue)
            {
                Hdl.SetInt(Port.Text.Trim()+"-D4000",test1.ToString());
                string v = "";
                Hdl.GetInt(Port.Text.Trim() + "-D4000", ref  v);
                if (v!=test1.ToString())
                {
                    MessageBox.Show("SetInt 异常！"+ test1+"   "+v);
                }
                test1++;
            }
            else
            {
                test1 = int.MinValue;
                Hdl.SetInt(Port.Text.Trim() + "-D4000", test1.ToString());
                string v = "";
                Hdl.GetInt(Port.Text.Trim() + "-D4000", ref v);
                if (v != test1.ToString())
                {
                    MessageBox.Show("SetInt 异常！" + test1 + "   " + v);
                }
            }

            if (test2< short.MaxValue)
            {
                Hdl.SetShort(Port.Text.Trim() + "-D3008", test2.ToString());
                string v = "";
                Hdl.GetShort(Port.Text.Trim() + "-D3008", ref v);
                if (v != test2.ToString())
                {
                    MessageBox.Show("SetShort 异常！" + test2 + "   " + v);
                }
                test2++;
            }
            else
            {
                test2 = short.MinValue;
                Hdl.SetShort(Port.Text.Trim() + "-D3008", test2.ToString());
                string v = "";
                Hdl.GetShort(Port.Text.Trim() + "-D3008", ref v);
                if (v != test2.ToString())
                {
                    MessageBox.Show("SetShort 异常！" + test2 + "   " + v);
                }
            }
            if (test3 < float.MaxValue)
            {
                Hdl.SetFloat(Port.Text.Trim() + "-D4002", test3.ToString());
                string v = "";
                Hdl.GetFloat(Port.Text.Trim() + "-D4002", ref v);
                if (v != test3.ToString())
                {
                    MessageBox.Show("SetFloat 异常！" + test3 + "   " + v);
                }
                test3 = test3+1.1f;
            }
            else
            {
                test3 = float.MinValue;
                Hdl.SetFloat(Port.Text.Trim() + "-D4002", test3.ToString());
                string v = "";
                Hdl.GetFloat(Port.Text.Trim() + "-D4002", ref v);
                if (v != test3.ToString())
                {
                    MessageBox.Show("SetFloat 异常！" + test3 + "   " + v);
                }
            }
            if (test4.Length<=20)
            {
                Hdl.SetString(Port.Text.Trim() + "-D4004", 20.ToString(), test4);
                string v = "";
                Hdl.GetString(Port.Text.Trim() + "-D4004", 20.ToString(), ref v);
                if (v != test4.ToString())
                {
                    MessageBox.Show("SetString 异常！" + test4 + "   " + v);
                }
                test4 = test4 + "a";
            }
            else
            {
                test4 = "";
                Hdl.SetString(Port.Text.Trim() + "-D4004", 20.ToString(), test4);
                string v = "";
                Hdl.GetString(Port.Text.Trim() + "-D4004", 20.ToString(), ref v);
                if (v != test4.ToString())
                {
                    MessageBox.Show("SetString 异常！" + test4 + "   " + v);
                }
            }
        }

        private void uiSwitch1_ValueChanged(object sender, bool value)
        {
            if (value)
            {
                timer1.Start();
            }
            else
            {
                timer1.Stop();
            }
        }
    }
}
