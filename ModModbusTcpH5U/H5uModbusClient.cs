
using System;
using System.Net.Sockets;
using System.Threading.Tasks;
using System.Linq;
using System.Threading;
using System.Text;

namespace ModModbusTcpH5U
{

    /// <summary>
    /// 带多线程锁的H5U PLC Modbus TCP通讯客户端（线程安全）
    /// </summary>
    public class H5uModbusClient : IDisposable
    {
        private TcpClient _tcpClient;
        private ushort _transactionId = 1; // 事务ID自增
        private readonly string _ipAddress;
        private readonly int _port;
        private const byte DefaultUnitId = 0x01; // H5U默认单元标识符

        /// <summary>
        /// 是否已连接
        /// </summary>
        public bool IsConnected { get {
                if (_tcpClient!=null&&_tcpClient.Client!=null&& _tcpClient.Connected)
                {
                    return true;
                }
                return false; } }//=> _tcpClient?.Connected ?? false;
        public string IpAddress => _ipAddress;
        public int Port => _port;

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="ipAddress">H5U的IP地址</param>
        /// <param name="port">Modbus TCP端口（默认502）</param>
        public H5uModbusClient(string ipAddress, int port = 502)
        {
            _ipAddress = ipAddress;
            _port = port;
            _tcpClient = new TcpClient();
            
        }

        #region 连接与断开（带锁保护）
        /// <summary>
        /// 连接H5U PLC（线程安全）
        /// </summary>
        public void Connect()
        {
            // 获取锁（最多等待5秒，避免无限阻塞）
           
            try
            {
                if (IsConnected) return ;

                if (_tcpClient == null)
                    _tcpClient = new TcpClient();
                _tcpClient.Connect(_ipAddress, _port);
                _tcpClient.SendTimeout = 10_000;
                _tcpClient.ReceiveTimeout = 3000; // 接收超时3秒
            }
            catch (Exception ex)
            {
                throw new Exception($"连接H5U失败：{ex.Message}");
            }
            finally
            {
            }
        }

        /// <summary>
        /// 断开连接（线程安全）
        /// </summary>
        public void Disconnect()
        {
            
          
            try
            {
                if (_tcpClient?.Connected ?? false)
                {
                    _tcpClient.Close();
                }
            }
            finally
            {
                _tcpClient = null;
            }
        }
        #endregion

        #region 核心通讯方法
        /// <summary>
        /// 发送Modbus请求并接收响应
        /// </summary>
        private  byte[] SendAndReceive(byte[] request)
        {

            try
            {
                if (!IsConnected)
                    throw new InvalidOperationException("未连接到H5U，请先调用ConnectAsync");

                NetworkStream stream = _tcpClient.GetStream();
                // 发送请求
                 stream.Write(request, 0, request.Length);
                // 读取响应MBAP头（7字节）
                byte[] mbapHeader = new byte[7];
                int bytesRead =  stream.ReadAsync(mbapHeader, 0, 7).Result;
                if (bytesRead != 7)
                    throw new Exception("读取响应头失败");

                // 解析MBAP头中的长度字段（后续字节数）
                if (BitConverter.IsLittleEndian)
                    Array.Reverse(mbapHeader, 4, 2); // 转换为大端字节序
                ushort dataLength = BitConverter.ToUInt16(mbapHeader, 4);

                // 读取完整响应数据
                byte[] responseData = new byte[dataLength-1];
                bytesRead = stream.ReadAsync(responseData, 0, dataLength-1).Result;
                if (bytesRead != (dataLength-1))
                    throw new Exception("响应数据不完整");

                // 此时totalRead == dataLength，数据完整
                // 组合完整响应（MBAP头 + 数据）
                return mbapHeader.Concat(responseData).ToArray();
            }
            catch (Exception ex)
            {
                throw new Exception($"通讯失败：{ex.Message}");
            }
            finally
            {
            }
        }

        /// <summary>
        /// 解析响应中的错误信息
        /// </summary>
        private void CheckForError(byte functionCode, byte[] responsePdu)
        {
            if ((functionCode & 0x80) != 0)
            {
                byte errorCode = responsePdu[1];
                string errorMsg = "";
                switch (errorCode)
                {
                    case 0x01:
                        errorMsg = "非法功能码";
                        break;
                    case 0x02:
                        errorMsg = "非法数据地址";
                        break;
                    case 0x03:
                        errorMsg = "非法数据值";
                        break;
                    case 0x04:
                        errorMsg = "服务器设备故障";
                        break;
                    default:
                        errorMsg = $"未知错误（错误码：0x{errorCode:X2}）";
                        break;
                }
                //string errorMsg = errorCode switch
                //{
                //    0x01 => "非法功能码",
                //    0x02 => "非法数据地址",
                //    0x03 => "非法数据值",
                //    0x04 => "服务器设备故障",
                //    _ => $"未知错误（错误码：0x{errorCode:X2}）"
                //};
                throw new Exception($"H5U返回错误：{errorMsg}");
            }
        }
        #endregion

        #region H5U寄存器操作（D区）

        #region D区Bit读写（操作寄存器的位）
        /// <summary>
        /// 读取D区寄存器的指定Bit
        /// </summary>
        /// <param name="registerAddress">D寄存器地址（如D100对应100）</param>
        /// <param name="bitIndex">Bit索引（0-15，对应Dxx.0到Dxx.15）</param>
        /// <returns>Bit状态（true=1，false=0）</returns>
        public bool ReadDRegisterBit(ushort registerAddress, byte bitIndex)
        {
            // 校验Bit索引范围（0-15）
            if (bitIndex < 0 || bitIndex > 15)
                throw new ArgumentOutOfRangeException(nameof(bitIndex), "Bit索引必须为0-15");

            // 1. 读取整个寄存器的值（16位）
            ushort[] registers = ReadHoldingRegisters(registerAddress, 1);
            if (registers.Length != 1)
                throw new Exception("读取D寄存器失败，无法解析Bit");
            ushort regValue = registers[0];

            // 2. 通过位运算提取指定Bit（第bitIndex位）
            // 例：bitIndex=3 → 1 << 3 = 0b1000 → 与寄存器值做AND运算，结果非0则为1
            return (regValue & (1 << bitIndex)) != 0;
        }

        /// <summary>
        /// 写入D区寄存器的指定Bit
        /// </summary>
        /// <param name="registerAddress">D寄存器地址</param>
        /// <param name="bitIndex">Bit索引（0-15）</param>
        /// <param name="value">Bit状态（true=1，false=0）</param>
        public void WriteDRegisterBit(ushort registerAddress, byte bitIndex, bool value)
        {
            // 校验Bit索引范围
            if (bitIndex < 0 || bitIndex > 15)
                throw new ArgumentOutOfRangeException(nameof(bitIndex), "Bit索引必须为0-15");

            // 1. 先读取当前寄存器的值（避免覆盖其他Bit）
            ushort[] registers = ReadHoldingRegisters(registerAddress, 1);
            if (registers.Length != 1)
                throw new Exception("读取D寄存器失败，无法写入Bit");
            ushort currentValue = registers[0];

            // 2. 通过位运算修改指定Bit（不影响其他位）
            ushort modifiedValue;
            if (value)
            {
                // 置位：与"1左移bitIndex位"做OR运算（保留其他位，目标位置1）
                modifiedValue = (ushort)(currentValue | (1 << bitIndex));
            }
            else
            {
                // 复位：与"1左移bitIndex位的非"做AND运算（保留其他位，目标位置0）
                modifiedValue = (ushort)(currentValue & ~(1 << bitIndex));
            }

            // 3. 将修改后的值写回寄存器
            WriteSingleRegister(registerAddress, modifiedValue);
        }
        #endregion
        /// <summary>
        /// 读取H5U的保持寄存器（线程安全）
        /// </summary>
        public ushort[] ReadHoldingRegisters(ushort startAddress, ushort count)
        {
            if (count < 1 || count > ModbusTcpPacketBuilder.MaxReadRegistersCount)
                throw new ArgumentOutOfRangeException(nameof(count), $"读取数量必须在1-{ModbusTcpPacketBuilder.MaxReadRegistersCount}之间");

            // 组装请求报文
            byte[] request = ModbusTcpPacketBuilder.BuildReadHoldingRegistersPacket(
                transactionId: _transactionId++,
                unitId: DefaultUnitId,
                startAddress: startAddress,
                count: count
            );

            // 发送请求并解析响应
            byte[] response =  SendAndReceive(request);
            byte[] pdu = response.Skip(7).ToArray(); // 跳过MBAP头（7）和单元ID（1）

            if (pdu.Length < 2)
                throw new Exception("响应格式错误");

            byte functionCode = pdu[0];
            CheckForError(functionCode, pdu);

            byte byteCount = pdu[1];
            if (byteCount != count * 2)
                throw new Exception("响应数据长度不匹配");

            ushort[] values = new ushort[count];
            for (int i = 0; i < count; i++)
            {
                byte[] valueBytes = new byte[2] { pdu[2 + i * 2], pdu[3 + i * 2] };
                if (BitConverter.IsLittleEndian)
                    Array.Reverse(valueBytes);
                values[i] = BitConverter.ToUInt16(valueBytes, 0);
            }

            return values;
        }

        /// <summary>
        /// 写入H5U的单个保持寄存器（线程安全）
        /// </summary>
        public void WriteSingleRegister(ushort address, ushort value)
        {
            byte[] request = ModbusTcpPacketBuilder.BuildWriteSingleRegisterPacket(
                transactionId: _transactionId++,
                unitId: DefaultUnitId,
                address: address,
                value: value
            );

            byte[] response =  SendAndReceive(request);
            byte[] pdu = response.Skip(7).ToArray();

            if (pdu.Length != 5)
                throw new Exception("响应格式错误");

            byte functionCode = pdu[0];
            CheckForError(functionCode, pdu);

            // 验证地址和值
            if (BitConverter.IsLittleEndian)
                Array.Reverse(pdu, 1, 2);
            ushort responseAddress = BitConverter.ToUInt16(pdu, 1);

            if (BitConverter.IsLittleEndian)
                Array.Reverse(pdu, 3, 2);
            ushort responseValue = BitConverter.ToUInt16(pdu, 3);

            if (responseAddress != address || responseValue != value)
                throw new Exception("写入数据不匹配");
        }

        /// <summary>
        /// 写入H5U的多个保持寄存器（线程安全）
        /// </summary>
        public void WriteMultipleRegisters(ushort startAddress, ushort[] values)
        {
            if (values == null || values.Length == 0 || values.Length > 123)
                throw new ArgumentOutOfRangeException(nameof(values), "写入数量必须在1-123之间");

            byte[] request = ModbusTcpPacketBuilder.BuildWriteMultipleRegistersPacket(
                transactionId: _transactionId++,
                unitId: DefaultUnitId,
                startAddress: startAddress,
                values: values
            );

            byte[] response = SendAndReceive(request);
            byte[] pdu = response.Skip(7).ToArray();

            if (pdu.Length != 5)
                throw new Exception("响应格式错误");

            byte functionCode = pdu[0];
            CheckForError(functionCode, pdu);

            // 验证地址和数量
            if (BitConverter.IsLittleEndian)
                Array.Reverse(pdu, 1, 2);
            ushort responseAddress = BitConverter.ToUInt16(pdu, 1);

            if (BitConverter.IsLittleEndian)
                Array.Reverse(pdu, 3, 2);
            ushort responseCount = BitConverter.ToUInt16(pdu, 3);

            if (responseAddress != startAddress || responseCount != values.Length)
                throw new Exception("写入数量不匹配");
        }
        #endregion

        #region 数据类型转换（适配H5U）
        #region 读写单个位（bit/线圈）
        /// <summary>
        /// 读取H5U的单个位（对应线圈，如M区，线程安全）
        /// </summary>
        /// <param name="address">位地址（0-based，如M0.0对应0，M0.1对应1）</param>
        /// <returns>位状态（true=1，false=0）</returns>
        public bool ReadBit(ushort address)
        {
            // 读取从address开始的1个位
            byte[] request = ModbusTcpPacketBuilder.BuildReadCoilsPacket(
                transactionId: _transactionId++,
                unitId: DefaultUnitId,
                startAddress: address,
                count: 1 // 仅读1位
            );

            // 发送请求并获取响应
            byte[] response = SendAndReceive(request);
            byte[] pdu = response.Skip(7).ToArray(); // 跳过MBAP头（7）和单元ID（1）

            if (pdu.Length < 2)
                throw new Exception("响应格式错误");

            // 检查错误
            byte functionCode = pdu[0];
            CheckForError(functionCode, pdu);

            // 解析响应：PDU格式为 功能码(1) + 字节数(1) + 数据(n字节)
            // 每字节包含8个位，第0位对应startAddress，第1位对应startAddress+1，以此类推
            byte byteCount = pdu[1];
            if (byteCount < 1)
                throw new Exception("响应数据为空");

            // 目标位在第一个字节中的位置（0-7）
            int bitPosition = address % 8;
            // 提取第一个字节的对应位
            return (pdu[2] & (1 << bitPosition)) != 0;
        }

        /// <summary>
        /// 写入H5U的单个位（对应线圈，如M区，线程安全）
        /// </summary>
        /// <param name="address">位地址（0-based）</param>
        /// <param name="value">位状态（true=1，false=0）</param>
        public void WriteBit(ushort address, bool value)
        {
            // 组装写单个线圈的报文
            byte[] request = ModbusTcpPacketBuilder.BuildWriteSingleCoilPacket(
                transactionId: _transactionId++,
                unitId: DefaultUnitId,
                address: address,
                value: value
            );

            // 发送请求并获取响应
            byte[] response =  SendAndReceive(request);
            byte[] pdu = response.Skip(7).ToArray();

            if (pdu.Length != 5)
                throw new Exception("响应格式错误");

            // 检查错误
            byte functionCode = pdu[0];
            CheckForError(functionCode, pdu);

            // 验证响应中的地址是否匹配
            ushort responseAddress = BitConverter.ToUInt16(pdu, 1);
            if (BitConverter.IsLittleEndian)
                Array.Reverse(pdu, 1, 2);
            responseAddress = BitConverter.ToUInt16(pdu, 1);

            // 验证响应中的值是否匹配（0xFF00=1，0x0000=0）
            ushort responseValue = BitConverter.ToUInt16(pdu, 3);
            if (BitConverter.IsLittleEndian)
                Array.Reverse(pdu, 3, 2);
            responseValue = BitConverter.ToUInt16(pdu, 3);

            ushort expectedValue = value ? (ushort)0xFF00 : (ushort)0x0000;
            if (responseAddress != address || responseValue != expectedValue)
                throw new Exception("写入位状态不匹配");
        }
        #endregion
        #region 读写16位有符号整数（short/Int16）
        /// <summary>
        /// 读取H5U的16位有符号整数（short，占用1个寄存器，D区，线程安全）
        /// </summary>
        /// <param name="address">寄存器地址（如D100对应100）</param>
        /// <returns>16位有符号整数（short）</returns>
        public short ReadInt16(ushort address)
        {
            // 读取1个寄存器（short为16位，对应1个寄存器）
            ushort[] registers =  ReadHoldingRegisters(address, 1);
            if (registers.Length != 1)
                throw new Exception("读取寄存器失败，无法解析为short");

            // 将无符号寄存器值转换为有符号short（直接强制转换，符号位自动处理）
            return (short)registers[0];
        }

        /// <summary>
        /// 写入16位有符号整数（short）到H5U（占用1个寄存器，D区）
        /// </summary>
        /// <param name="address">寄存器地址</param>
        /// <param name="value">16位有符号整数（short）</param>
        public void WriteInt16(ushort address, short value)
        {
            // 将short转换为ushort（寄存器存储为16位无符号，值的二进制表示不变）
            ushort regValue = (ushort)value;

            // 写入单个寄存器
             WriteSingleRegister(address, regValue);
        }
        #endregion
        #region 读写32位整数（Int32）
        /// <summary>
        /// 读取H5U的32位整数（占用2个连续寄存器，D区，线程安全）
        /// </summary>
        /// <param name="startAddress">起始地址（如D100对应100，占用D100和D101）</param>
        /// <returns>32位整数</returns>
        public int ReadInt32(ushort startAddress)
        {
            // 读取2个连续寄存器（32位整数占用2个16位寄存器）
            ushort[] registers =  ReadHoldingRegisters(startAddress, 2);
            if (registers.Length != 2)
                throw new Exception("读取寄存器数量不足，无法解析为Int32");

            // 组合为4字节数组（H5U采用大端存储）
            byte[] intBytes = new byte[4];
            var b1 = BitConverter.GetBytes(registers[0]);
            var b2 = BitConverter.GetBytes(registers[1]);
            //// 转换为系统字节序（Windows为小端）
            //if (BitConverter.IsLittleEndian)
            //    Array.Reverse(b1);
            //// 转换为系统字节序（Windows为小端）
            //if (BitConverter.IsLittleEndian)
            //    Array.Reverse(b2);
            // 第一个寄存器（高16位）
            Buffer.BlockCopy(b1, 0, intBytes,0, 2);
            // 第二个寄存器（低16位）
            Buffer.BlockCopy(b2, 0, intBytes, 2, 2);

            //// 转换为系统字节序（Windows为小端）
            //if (BitConverter.IsLittleEndian)
            //    Array.Reverse(intBytes);

            // 解析为Int32
            return BitConverter.ToInt32(intBytes, 0);
        }

        /// <summary>
        /// 写入H5U的32位整数（占用2个连续寄存器，D区，线程安全）
        /// </summary>
        /// <param name="startAddress">起始地址</param>
        /// <param name="value">32位整数</param>
        public void WriteInt32(ushort startAddress, int value)
        {
            // 将Int32转换为字节数组
            byte[] intBytes = BitConverter.GetBytes(value);

            //// 转换为大端字节序（H5U存储格式）
            //if (BitConverter.IsLittleEndian)
            //    Array.Reverse(intBytes);

            // 拆分为2个16位寄存器（高16位和低16位）
            ushort highReg = BitConverter.ToUInt16(intBytes, 0); // 高16位
            ushort lowReg = BitConverter.ToUInt16(intBytes, 2);  // 低16位

            // 写入2个连续寄存器
             WriteMultipleRegisters(startAddress, new[] { highReg ,lowReg });
        }
        #endregion
        #region 读写64位双精度浮点数（double）
        /// <summary>
        /// 读取H5U的64位双精度浮点数（占用4个连续寄存器，D区，线程安全）
        /// </summary>
        /// <param name="startAddress">起始地址（如D100对应100，占用D100~D103）</param>
        /// <returns>64位双精度浮点数</returns>
        public double ReadDouble(ushort startAddress)
        {
            // 读取4个连续寄存器（64位double占用4个16位寄存器）
            ushort[] registers =  ReadHoldingRegisters(startAddress, 4);
            if (registers.Length != 4)
                throw new Exception("读取寄存器数量不足，无法解析为double");

            // 组合为8字节数组（H5U采用大端存储）
            byte[] doubleBytes = new byte[8];
            // 依次写入4个寄存器的字节（每个寄存器2字节）
            Buffer.BlockCopy(BitConverter.GetBytes(registers[0]), 0, doubleBytes, 0, 2);  // 第1个寄存器（最高16位）
            Buffer.BlockCopy(BitConverter.GetBytes(registers[1]), 0, doubleBytes, 2, 2);  // 第2个寄存器
            Buffer.BlockCopy(BitConverter.GetBytes(registers[2]), 0, doubleBytes, 4, 2);  // 第3个寄存器
            Buffer.BlockCopy(BitConverter.GetBytes(registers[3]), 0, doubleBytes, 6, 2);  // 第4个寄存器（最低16位）

            // 转换为系统字节序（Windows为小端）
            if (BitConverter.IsLittleEndian)
                Array.Reverse(doubleBytes);

            // 解析为double
            return BitConverter.ToDouble(doubleBytes, 0);
        }

        /// <summary>
        /// 写入H5U的64位双精度浮点数（占用4个连续寄存器，D区，线程安全）
        /// </summary>
        /// <param name="startAddress">起始地址</param>
        /// <param name="value">64位双精度浮点数</param>
        public void WriteDouble(ushort startAddress, double value)
        {
            // 将double转换为8字节数组
            byte[] doubleBytes = BitConverter.GetBytes(value);

            // 转换为大端字节序（H5U存储格式）
            if (BitConverter.IsLittleEndian)
                Array.Reverse(doubleBytes);

            // 拆分为4个16位寄存器（按大端顺序，从高到低）
            ushort reg1 = BitConverter.ToUInt16(doubleBytes, 0);  // 最高16位（第1个寄存器）
            ushort reg2 = BitConverter.ToUInt16(doubleBytes, 2);  // 第2个寄存器
            ushort reg3 = BitConverter.ToUInt16(doubleBytes, 4);  // 第3个寄存器
            ushort reg4 = BitConverter.ToUInt16(doubleBytes, 6);  // 最低16位（第4个寄存器）

            // 写入4个连续寄存器
             WriteMultipleRegisters(startAddress, new[] { reg1, reg2, reg3, reg4 });
        }
        #endregion
        /// <summary>
        /// 读取H5U的32位浮点数（线程安全）
        /// </summary>
        public float ReadFloat(ushort startAddress)
        {
            ushort[] registers =  ReadHoldingRegisters(startAddress, 2);
            byte[] floatBytes = new byte[4];
            Buffer.BlockCopy(BitConverter.GetBytes(registers[0]), 0, floatBytes, 0, 2);
            Buffer.BlockCopy(BitConverter.GetBytes(registers[1]), 0, floatBytes, 2, 2);
            //if (BitConverter.IsLittleEndian)
            //    Array.Reverse(floatBytes);
            return BitConverter.ToSingle(floatBytes, 0);
        }

        /// <summary>
        /// 写入H5U的32位浮点数（线程安全）
        /// </summary>
        public void WriteFloat(ushort startAddress, float value)
        {
            byte[] floatBytes = BitConverter.GetBytes(value);
            //if (BitConverter.IsLittleEndian)
            //    Array.Reverse(floatBytes);

            ushort reg1 = BitConverter.ToUInt16(floatBytes, 0);
            ushort reg2 = BitConverter.ToUInt16(floatBytes, 2);
             WriteMultipleRegisters(startAddress, new[] { reg1, reg2 });
        }

        #region 读写字符串（String）
        /// <summary>
        /// 读取H5U的字符串（存储在连续寄存器中，线程安全）
        /// </summary>
        /// <param name="startAddress">起始地址（如D100对应100）</param>
        /// <param name="registerCount">读取的寄存器数量（每个寄存器存储2个ASCII字符）</param>
        /// <param name="encoding">字符串编码（默认ASCII）</param>
        /// <returns>解析后的字符串（自动过滤空字符'\0'）</returns>
        public string ReadString(ushort startAddress, ushort registerCount, Encoding encoding = null)
        {
            if (registerCount < 1)
                throw new ArgumentOutOfRangeException(nameof(registerCount), "寄存器数量必须大于0");

            // 读取指定数量的寄存器
            ushort[] registers =  ReadHoldingRegisters(startAddress, registerCount);
            if (registers.Length != registerCount)
                throw new Exception("读取寄存器数量不足，无法解析为字符串");

            // 每个寄存器拆分为2个字节（高8位和低8位）
            byte[] stringBytes = new byte[registerCount * 2];
            for (int i = 0; i < registerCount; i++)
            {
                ushort regValue = registers[i];
                 // 高8位（第2个字符）
                stringBytes[i * 2 + 1] = (byte)(regValue >> 8);
                // 低8位（第1个字符）
                stringBytes[i * 2 ] = (byte)(regValue & 0xFF);
            
            }

            // 转换编码（默认ASCII）
            if (encoding == null)
            {
                encoding = Encoding.ASCII;
            }
            string result = encoding.GetString(stringBytes);

            // 过滤字符串后的空字符（'\0'）
            int nullIndex = result.IndexOf('\0');
            return nullIndex >= 0 ? result.Substring(0, nullIndex) : result;
        }

        /// <summary>
        /// 写入字符串到H5U（存储在连续寄存器中，线程安全）
        /// </summary>
        /// <param name="startAddress">起始地址</param>
        /// <param name="value">要写入的字符串</param>
        /// <param name="maxRegisterCount">最大寄存器数量（限制存储长度，防止越界）</param>
        /// <param name="encoding">字符串编码（默认ASCII）</param>
        public void WriteString(ushort startAddress, string value, ushort maxRegisterCount, Encoding encoding = null)
        {
            if (maxRegisterCount < 1)
                throw new ArgumentOutOfRangeException(nameof(maxRegisterCount), "最大寄存器数量必须大于0");
            if (value == null)
                value = string.Empty;
            // 转换字符串为字节数组（默认ASCII编码）
            if (encoding == null)
            {
                encoding = Encoding.ASCII;
            }
            // 1. 将新字符串转换为字节数组
            byte[] stringBytes = encoding.GetBytes(value);

            // 2. 计算新字符串需要的寄存器数量（向上取整）
            int requiredRegisterCount = (stringBytes.Length + 1) / 2;

            // 3. 校验总寄存器数量是否足够（必须≥所需数量，否则字符串会被截断）
            if (requiredRegisterCount > maxRegisterCount)
                throw new ArgumentException($"总寄存器数量不足：字符串需要{requiredRegisterCount}个，实际指定{maxRegisterCount}个");

            // 4. 创建总长度为 totalRegisterCount×2 的字节数组（确保覆盖所有寄存器）
            byte[] allBytes = new byte[maxRegisterCount * 2];
            // 复制新字符串的字节（不足部分自动填充0）
            Buffer.BlockCopy(stringBytes, 0, allBytes, 0, Math.Min(stringBytes.Length, allBytes.Length));



            // 转换为寄存器数组（每2字节组成1个16位寄存器）
            ushort[] registers = new ushort[maxRegisterCount];
            for (int i = 0; i < maxRegisterCount; i++)
            {
                // 高8位 + 低8位组成16位寄存器
                registers[i] = (ushort)((allBytes[i * 2+1] << 8) | allBytes[i * 2 ]);
            }

            // 写入寄存器
             WriteMultipleRegisters(startAddress, registers);
        }
        #endregion
        #endregion

        #region 资源释放
        public void Dispose()
        {
            // 释放锁资源和TcpClient
   
            Disconnect();
            _tcpClient?.Dispose();
            _tcpClient = null;
        }
        #endregion
    }
}


