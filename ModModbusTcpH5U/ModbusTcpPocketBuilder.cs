using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ModModbusTcpH5U
{

    /// <summary>
    /// Modbus TCP报文组装工具类
    /// </summary>
    public static class ModbusTcpPacketBuilder
    {
        #region 常量定义
        /// <summary>
        /// 功能码：读线圈（0x01）
        /// </summary>
        public const byte ReadCoils = 0x01;
        /// <summary>
        /// 功能码：读离散输入（0x02）
        /// </summary>
        public const byte ReadDiscreteInputs = 0x02;
        /// <summary>
        /// 功能码：读保持寄存器（0x03）
        /// </summary>
        public const byte ReadHoldingRegisters = 0x03;
        /// <summary>
        /// 功能码：读输入寄存器（0x04）
        /// </summary>
        public const byte ReadInputRegisters = 0x04;
        /// <summary>
        /// 功能码：写单个线圈（0x05）
        /// </summary>
        public const byte WriteSingleCoil = 0x05;
        /// <summary>
        /// 功能码：写单个寄存器（0x06）
        /// </summary>
        public const byte WriteSingleRegister = 0x06;
        /// <summary>
        /// 功能码：写多个寄存器（0x10）
        /// </summary>
        public const byte WriteMultipleRegisters = 0x10;

        /// <summary>
        /// 线圈/寄存器最大读取数量（协议限制）
        /// </summary>
        public const ushort MaxReadCoilsCount = 2000;
        public const ushort MaxReadRegistersCount = 125;
        #endregion

        #region 辅助方法（字节序转换）
        /// <summary>
        /// 将16位无符号整数转换为大端字节数组（Modbus协议使用大端）
        /// </summary>
        private static byte[] ToBigEndianBytes(ushort value)
        {
            byte[] bytes = BitConverter.GetBytes(value);
            if (BitConverter.IsLittleEndian)
                Array.Reverse(bytes); // 小端系统需反转字节
            return bytes;
        }

        /// <summary>
        /// 将32位无符号整数转换为大端字节数组（用于扩展）
        /// </summary>
        private static byte[] ToBigEndianBytes(uint value)
        {
            byte[] bytes = BitConverter.GetBytes(value);
            if (BitConverter.IsLittleEndian)
                Array.Reverse(bytes);
            return bytes;
        }
        #endregion

        #region 报文组装方法
        #region 线圈（位）操作报文组装
        /// <summary>
        /// 组装“读线圈（位）”报文（功能码0x01）
        /// </summary>
        /// <param name="transactionId">事务ID</param>
        /// <param name="unitId">单元ID</param>
        /// <param name="startAddress">起始位地址（0-based）</param>
        /// <param name="count">读取位数（1-2000）</param>
        /// <returns>报文字节数组</returns>
        public static byte[] BuildReadCoilsPacket(ushort transactionId, byte unitId, ushort startAddress, ushort count)
        {
            if (count < 1 || count > MaxReadCoilsCount)
                throw new ArgumentOutOfRangeException(nameof(count), $"读取位数必须在1-{MaxReadCoilsCount}之间");

            // PDU数据：起始地址（2字节） + 数量（2字节）
            byte[] startAddrBytes = ToBigEndianBytes(startAddress);
            byte[] countBytes = ToBigEndianBytes(count);
            byte[] pduData = startAddrBytes.Concat(countBytes).ToArray();

            return BuildPacket(transactionId, unitId, ReadCoils, pduData);
        }

        /// <summary>
        /// 组装“写单个线圈（位）”报文（功能码0x05）
        /// </summary>
        /// <param name="transactionId">事务ID</param>
        /// <param name="unitId">单元ID</param>
        /// <param name="address">位地址（0-based）</param>
        /// <param name="value">位状态（true=1，false=0）</param>
        /// <returns>报文字节数组</returns>
        public static byte[] BuildWriteSingleCoilPacket(ushort transactionId, byte unitId, ushort address, bool value)
        {
            // PDU数据：地址（2字节） + 值（2字节，Modbus规定：1→0xFF00，0→0x0000）
            byte[] addressBytes = ToBigEndianBytes(address);
            ushort valueCode = value ? (ushort)0xFF00 : (ushort)0x0000;
            byte[] valueBytes = ToBigEndianBytes(valueCode);
            byte[] pduData = addressBytes.Concat(valueBytes).ToArray();

            return BuildPacket(transactionId, unitId, WriteSingleCoil, pduData);
        }
        #endregion
        /// <summary>
        /// 构建Modbus TCP报文（通用入口）
        /// </summary>
        /// <param name="transactionId">事务ID（2字节）</param>
        /// <param name="unitId">单元标识符（1字节，通常为1）</param>
        /// <param name="functionCode">功能码</param>
        /// <param name="pduData">PDU数据部分（功能码后的字节）</param>
        /// <returns>完整Modbus TCP报文字节数组</returns>
        public static byte[] BuildPacket(ushort transactionId, byte unitId, byte functionCode, byte[] pduData)
        {
            // 1. 构建MBAP头
            byte[] transactionIdBytes = ToBigEndianBytes(transactionId); // 事务ID（2字节）
            byte[] protocolIdBytes = { 0x00, 0x00 }; // 协议ID固定为0（2字节）
            ushort length = (ushort)(1 + 1 + pduData.Length); // 长度 = 单元ID(1) + 功能码(1) + PDU数据长度
            byte[] lengthBytes = ToBigEndianBytes(length); // 长度（2字节）

            // 2. 构建PDU（功能码 + 数据）
            byte[] pdu = new byte[1 + pduData.Length];
            pdu[0] = functionCode; // 功能码（1字节）
            Buffer.BlockCopy(pduData, 0, pdu, 1, pduData.Length);

            // 3. 组合完整报文（MBAP头 + 单元ID + PDU）
            byte[] packet = new byte[7 + 1 + pdu.Length - 1]; // 7字节MBAP + 1字节单元ID + PDU（已包含功能码）
            int offset = 0;

            // 复制MBAP头
            Buffer.BlockCopy(transactionIdBytes, 0, packet, offset, 2); offset += 2;
            Buffer.BlockCopy(protocolIdBytes, 0, packet, offset, 2); offset += 2;
            Buffer.BlockCopy(lengthBytes, 0, packet, offset, 2); offset += 2;

            // 复制单元ID
            packet[offset] = unitId; offset += 1;

            // 复制PDU
            Buffer.BlockCopy(pdu, 0, packet, offset, pdu.Length);

            return packet;
        }

        /// <summary>
        /// 组装“读保持寄存器”报文（功能码0x03）
        /// </summary>
        /// <param name="transactionId">事务ID</param>
        /// <param name="unitId">单元ID</param>
        /// <param name="startAddress">起始地址（0-based）</param>
        /// <param name="count">读取数量（1-125）</param>
        /// <returns>报文字节数组</returns>
        public static byte[] BuildReadHoldingRegistersPacket(ushort transactionId, byte unitId, ushort startAddress, ushort count)
        {
            // 校验参数
            if (count < 1 || count > MaxReadRegistersCount)
                throw new ArgumentOutOfRangeException(nameof(count), $"读取数量必须在1-{MaxReadRegistersCount}之间");

            // PDU数据部分：起始地址（2字节） + 数量（2字节）
            byte[] startAddressBytes = ToBigEndianBytes(startAddress);
            byte[] countBytes = ToBigEndianBytes(count);
            byte[] pduData = startAddressBytes.Concat(countBytes).ToArray();

            // 构建完整报文
            return BuildPacket(transactionId, unitId, ReadHoldingRegisters, pduData);
        }

        /// <summary>
        /// 组装“写单个寄存器”报文（功能码0x06）
        /// </summary>
        /// <param name="transactionId">事务ID</param>
        /// <param name="unitId">单元ID</param>
        /// <param name="address">寄存器地址（0-based）</param>
        /// <param name="value">写入值</param>
        /// <returns>报文字节数组</returns>
        public static byte[] BuildWriteSingleRegisterPacket(ushort transactionId, byte unitId, ushort address, ushort value)
        {
            // PDU数据部分：地址（2字节） + 值（2字节）
            byte[] addressBytes = ToBigEndianBytes(address);
            byte[] valueBytes = ToBigEndianBytes(value);
            byte[] pduData = addressBytes.Concat(valueBytes).ToArray();

            return BuildPacket(transactionId, unitId, WriteSingleRegister, pduData);
        }

        /// <summary>
        /// 组装“写多个寄存器”报文（功能码0x10）
        /// </summary>
        /// <param name="transactionId">事务ID</param>
        /// <param name="unitId">单元ID</param>
        /// <param name="startAddress">起始地址（0-based）</param>
        /// <param name="values">写入的寄存器值数组（每个值16位）</param>
        /// <returns>报文字节数组</returns>
        public static byte[] BuildWriteMultipleRegistersPacket(ushort transactionId, byte unitId, ushort startAddress, ushort[] values)
        {
            if (values == null || values.Length == 0 || values.Length > 123)
                throw new ArgumentOutOfRangeException(nameof(values), $"写入数量必须在1-123之间");

            // PDU数据部分：起始地址（2字节） + 数量（2字节） + 字节数（1字节） + 数据（每个值2字节）
            byte[] startAddressBytes = ToBigEndianBytes(startAddress);
            ushort count = (ushort)values.Length;
            byte[] countBytes = ToBigEndianBytes(count);
            byte byteCount = (byte)(count * 2); // 总字节数 = 数量 * 2

            // 转换值为大端字节数组并拼接
            byte[] valueBytes = new byte[count * 2];
            for (int i = 0; i < count; i++)
            {
                byte[] valBytes = ToBigEndianBytes(values[i]);
                Buffer.BlockCopy(valBytes, 0, valueBytes, i * 2, 2);
            }

            // 拼接PDU数据
            byte[] pduData = startAddressBytes
                .Concat(countBytes)
                .Concat(new[] { byteCount })
                .Concat(valueBytes)
                .ToArray();

            return BuildPacket(transactionId, unitId, WriteMultipleRegisters, pduData);
        }

        // 其他功能码（读线圈、写线圈等）可参考上述格式扩展
        #endregion
    }
}

