using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace ModModbusTcpH5U
{
    public class Hdl
    {
        static readonly string path = Path.Combine(Environment.CurrentDirectory, "Config", "ModModbusTcpH5U.ini");
        internal static Dictionary<string, Tuple<H5uModbusClient, object>> clientsDic = new Dictionary<string, Tuple<H5uModbusClient, object>>();
        public static void Init()
        {

            try
            {
                if (!System.IO.Directory.Exists(Path.GetDirectoryName(path)))
                {
                    System.IO.Directory.CreateDirectory(Path.GetDirectoryName(path));
                }
                if (!System.IO.File.Exists(path))
                {
                    System.IO.File.Create(path).Close();
                }
                var names = IniHelper.ReadSectionNames(path);
                string[] strs;
                if (names != null && names.Count > 0)
                {
                    foreach (var item in names)
                    {
                        strs = item.Split('_');
                        if (strs.Length == 2 && strs[0] == "PLC")
                        {
                            string ip = IniHelper.ReadString(path, item, "IP", "192.168.11.11");
                            int port = IniHelper.ReadInt32(path, item, "Port", 502);
                            var client = new H5uModbusClient(ip, port);
                            client.Connect();
                            clientsDic.Add(strs[1], new Tuple<H5uModbusClient, object>(client, new object()));
                            Thread.Sleep(200);
                        }
                    }
                }
            }
            catch (Exception EX)
            {
                System.Windows.Forms.MessageBox.Show(EX.ToString());
            }
        }
        public static bool Open(string plcno)//0
        {
            try
            {
                if (clientsDic.Keys.Contains(plcno))
                {
                    if (clientsDic[plcno].Item1 != null)
                    {
                        if (clientsDic[plcno].Item1.IsConnected)
                        {
                            clientsDic[plcno].Item1.Disconnect();
                            Thread.Sleep(500);
                        }
                        clientsDic[plcno].Item1.Connect();
                        return true;
                    }
                }
            }
            catch (Exception EX)
            {
                System.Windows.Forms.MessageBox.Show(EX.ToString());
            }

            return false;
        }
        public static bool Close(string plcno)//0
        {
            try
            {
                if (clientsDic.Keys.Contains(plcno))
                {
                    if (clientsDic[plcno].Item1 != null && clientsDic[plcno].Item1.IsConnected)
                    {
                        clientsDic[plcno].Item1.Disconnect(); return true;
                    }
                }
            }
            catch (Exception EX)
            {
                System.Windows.Forms.MessageBox.Show(EX.ToString());
            }
            return false;
        }
        /// <summary>
        /// 软件关闭时调用事件
        /// </summary>
        public static void CloseFun()
        {
            try
            {
                foreach (string str in clientsDic.Keys)
                {
                    Close(str);
                }
            }
            catch (Exception EX)
            {
                System.Windows.Forms.MessageBox.Show(EX.ToString());
            }
        }
        /// <summary>
        /// 设置位状态
        /// </summary>
        /// <param name="Address">0-M10</param>
        /// <param name="value">1/0</param>
        /// <returns>返回-1异常;返回0正常</returns>
        public static short SetBit(string Address, string Value)
        {
            try
            {
                string[] ns = Address.Split('-');
                lock (clientsDic[ns[0]].Item2)
                {
                    string[] bitsAddr = ns[1].Split('.');
                    if (bitsAddr.Count() > 1)
                    {
                        ushort index = Convert.ToUInt16(bitsAddr[0].Substring(1, bitsAddr[0].Length - 1));
                        byte bit = Convert.ToByte(bitsAddr[1]);
                        if (Value == "1")
                        {
                            clientsDic[ns[0]].Item1.WriteDRegisterBit(index, bit, true);
                            return 0;
                        }
                        else
                        {
                            clientsDic[ns[0]].Item1.WriteDRegisterBit(index, bit, false);
                            return 0;
                        }
                    }
                    else
                    {
                        throw new Exception("GetBit地址格式错误！");
                    }

                }
            }
            catch (Exception ex)
            {
                System.Windows.Forms.MessageBox.Show(ex.ToString());
            }
            return -1;
        }
        /// <summary>
        /// 设置单字
        /// </summary>
        /// <param name="Address">0-D10/0-D20-2</param>
        /// <param name="value">1</param>
        /// <returns>返回-1异常;返回0正常</returns>
        public static short SetShort(string Address, string Value)
        {
            try
            {
                string[] ns = Address.Split('-');
                lock (clientsDic[ns[0]].Item2)
                {
                    ushort index = Convert.ToUInt16(ns[1].Substring(1, ns[1].Length - 1));
                    clientsDic[ns[0]].Item1.WriteInt16(index, Convert.ToInt16(Value));
                    return 0;
                }
            }
            catch (Exception EX)
            {
                System.Windows.Forms.MessageBox.Show(EX.ToString());
            }
            return -1;
        }
        public static short SetInt(string Address, string Value)
        {
            try
            {
                string[] ns = Address.Split('-');
                lock (clientsDic[ns[0]].Item2)
                {
                    ushort index = Convert.ToUInt16(ns[1].Substring(1, ns[1].Length - 1));
                    clientsDic[ns[0]].Item1.WriteInt32(index, Convert.ToInt32(Value));
                    return 0;
                }
            }
            catch (Exception EX)
            {
                System.Windows.Forms.MessageBox.Show(EX.ToString());
            }
            return -1;
        }

        public static short SetFloat(string Address, string Value)
        {
            try
            {
                string[] ns = Address.Split('-');
                lock (clientsDic[ns[0]].Item2)
                {
                    ushort index = Convert.ToUInt16(ns[1].Substring(1, ns[1].Length - 1));
                    clientsDic[ns[0]].Item1.WriteFloat(index, Convert.ToSingle(Value));
                    return 0;
                }
            }
            catch (Exception EX)
            {
                System.Windows.Forms.MessageBox.Show(EX.ToString());
            }
            return -1;
        }


        /// <summary>
        /// 读取位状态
        /// </summary>
        /// <param name="name">0-M100</param>
        /// <param name="vaule">当前状态</param>
        public static short GetBit(string name, ref string vaule)
        {
            try
            {
                string[] ns = name.Split('-');
                lock (clientsDic[ns[0]].Item2)
                {
                    string[] bs = ns[1].Split('.');
                    if (bs.Count()>1)
                    {
                        ushort index = Convert.ToUInt16(ns[1].Substring(1, ns[1].Length - 1));
                        byte bits = Convert.ToByte(bs[1]);
                        vaule = clientsDic[ns[0]].Item1.ReadDRegisterBit(index, bits) ? "1" : "0";
                        return 0;
                    }
                    else
                    {
                        throw new Exception("GetBit地址格式错误！");
                    }
                }
            }
            catch (Exception EX)
            {
                System.Windows.Forms.MessageBox.Show(EX.ToString());
            }
            return -1;
        }

        /// <summary>
        /// 读取单字
        /// </summary>
        /// <param name="Address">0-D10/0-D20-2</param>
        /// <param name="value">1</param>
        /// <returns>返回-1异常;返回0正常</returns>
        public static short GetShort(string Address, ref string Value)
        {
            try
            {
                string[] ns = Address.Split('-');
                lock (clientsDic[ns[0]].Item2)
                {
                    ushort index = Convert.ToUInt16(ns[1].Substring(1, ns[1].Length - 1));
                    Value = clientsDic[ns[0]].Item1.ReadInt16(index).ToString();
                    return 0;
                }
            }
            catch (Exception EX)
            {
                System.Windows.Forms.MessageBox.Show(EX.ToString());
            }
            return -1;
        }
        /// <summary>
        /// 设置双字
        /// </summary>
        /// <param name="Address">0-D10/0-D20-2</param>
        /// <param name="value">1</param>
        /// <returns>返回-1异常;返回0正常</returns>
        public static short GetInt(string Address, ref string Value)
        {
            try
            {
                string[] ns = Address.Split('-');
                lock (clientsDic[ns[0]].Item2)
                {
                    ushort index = Convert.ToUInt16(ns[1].Substring(1, ns[1].Length - 1));
                    Value = clientsDic[ns[0]].Item1.ReadInt32(index).ToString();
                    return 0;
                }
            }
            catch { }
            return -1;
        }
        /// <summary>
        /// 读取双字
        /// </summary>
        /// <param name="Address">0-D10/0-D20-2</param>
        /// <param name="value">1</param>
        /// <returns>返回-1异常;返回0正常</returns>
        public static short GetFloat(string Address, ref string Value)
        {
            try
            {
                string[] ns = Address.Split('-');
                lock (clientsDic[ns[0]].Item2)
                {
                    ushort index = Convert.ToUInt16(ns[1].Substring(1, ns[1].Length - 1));
                    Value = clientsDic[ns[0]].Item1.ReadFloat(index).ToString();
                    return 0;
                }
            }
            catch { }
            return -1;
        }
        public static short GetString(string Address, string nCount, ref string Value)
        {
            try
            {
                string[] ns = Address.Split('-');
                lock (clientsDic[ns[0]].Item2)
                {
                    ushort index = Convert.ToUInt16(ns[1].Substring(1, ns[1].Length - 1));
                    Value = clientsDic[ns[0]].Item1.ReadString(index, Convert.ToUInt16(nCount)).ToString();
                    return 0;
                }
            }
            catch { }
            return -1;
        }
        public static short SetString(string Address, string nCount, string Value)
        {
            try
            {
                string[] ns = Address.Split('-');
                lock (clientsDic[ns[0]].Item2)
                {
                    ushort index = Convert.ToUInt16(ns[1].Substring(1, ns[1].Length - 1));
                    clientsDic[ns[0]].Item1.WriteString(index, Value, Convert.ToUInt16(nCount));
                    return 0;
                }
            }
            catch { }
            return -1;
        }
    }
}
