namespace FireflyLite.Communication.Models
{
    /// <summary>
    /// Modbus功能码枚举
    /// </summary>
    public enum ModbusFunctionCode : byte
    {
        /// <summary>
        /// 读取线圈状态（Read Coils）
        /// </summary>
        ReadCoils = 0x01,

        /// <summary>
        /// 读取离散输入（Read Discrete Inputs）
        /// </summary>
        ReadDiscreteInputs = 0x02,

        /// <summary>
        /// 读取保持寄存器（Read Holding Registers）
        /// </summary>
        ReadHoldingRegisters = 0x03,

        /// <summary>
        /// 读取输入寄存器（Read Input Registers）
        /// </summary>
        ReadInputRegisters = 0x04,

        /// <summary>
        /// 写单个线圈（Write Single Coil）
        /// </summary>
        WriteSingleCoil = 0x05,

        /// <summary>
        /// 写单个寄存器（Write Single Register）
        /// </summary>
        WriteSingleRegister = 0x06,

        /// <summary>
        /// 写多个线圈（Write Multiple Coils）
        /// </summary>
        WriteMultipleCoils = 0x0F,

        /// <summary>
        /// 写多个寄存器（Write Multiple Registers）
        /// </summary>
        WriteMultipleRegisters = 0x10
    }

    /// <summary>
    /// Modbus异常码枚举
    /// </summary>
    public enum ModbusExceptionCode : byte
    {
        /// <summary>
        /// 非法功能码（Illegal Function）
        /// </summary>
        IllegalFunction = 0x01,

        /// <summary>
        /// 非法数据地址（Illegal Data Address）
        /// </summary>
        IllegalDataAddress = 0x02,

        /// <summary>
        /// 非法数据值（Illegal Data Value）
        /// </summary>
        IllegalDataValue = 0x03,

        /// <summary>
        /// 从站设备故障（Slave Device Failure）
        /// </summary>
        SlaveDeviceFailure = 0x04,

        /// <summary>
        /// 确认（Acknowledge）
        /// </summary>
        Acknowledge = 0x05,

        /// <summary>
        /// 从站设备忙（Slave Device Busy）
        /// </summary>
        SlaveDeviceBusy = 0x06,

        /// <summary>
        /// 负校验和（Negative Acknowledge）
        /// </summary>
        NegativeAcknowledge = 0x07,

        /// <summary>
        /// 内存奇偶错误（Memory Parity Error）
        /// </summary>
        MemoryParityError = 0x08,

        /// <summary>
        /// 不可用网关路径（Gateway Path Unavailable）
        /// </summary>
        GatewayPathUnavailable = 0x0A,

        /// <summary>
        /// 网关目标设备无响应（Gateway Target Device Failed to Respond）
        /// </summary>
        GatewayTargetDeviceFailedToRespond = 0x0B
    }

    /// <summary>
    /// Modbus RTU请求
    /// <para>
    /// 用于Modbus RTU协议的请求数据结构。
    /// </para>
    /// </summary>
    public class ModbusRequest
    {
        /// <summary>
        /// 从站地址
        /// </summary>
        public byte SlaveId { get; set; }

        /// <summary>
        /// 功能码
        /// </summary>
        public ModbusFunctionCode FunctionCode { get; set; }

        /// <summary>
        /// 数据
        /// <para>功能码相关的数据内容</para>
        /// </summary>
        public byte[] Data { get; set; }
    }

    /// <summary>
    /// Modbus RTU响应
    /// <para>
    /// 用于Modbus RTU协议的响应数据结构。
    /// </para>
    /// </summary>
    public class ModbusResponse
    {
        /// <summary>
        /// 从站地址
        /// </summary>
        public byte SlaveId { get; set; }

        /// <summary>
        /// 功能码
        /// </summary>
        public ModbusFunctionCode FunctionCode { get; set; }

        /// <summary>
        /// 数据
        /// <para>功能码相关的数据内容</para>
        /// </summary>
        public byte[] Data { get; set; }

        /// <summary>
        /// 异常码
        /// <para>如果响应是异常响应，则包含异常码</para>
        /// </summary>
        public ModbusExceptionCode? ExceptionCode { get; set; }

        /// <summary>
        /// 是否为异常响应
        /// </summary>
        public bool IsException => ExceptionCode.HasValue;
    }

    /// <summary>
    /// Modbus TCP请求
    /// <para>
    /// 用于Modbus TCP协议的请求数据结构。
    /// </para>
    /// </summary>
    public class ModbusTcpRequest
    {
        /// <summary>
        /// 事务标识符
        /// <para>用于请求和响应的匹配</para>
        /// </summary>
        public ushort TransactionId { get; set; }

        /// <summary>
        /// 单元标识符
        /// <para>对应Modbus RTU的从站地址</para>
        /// </summary>
        public byte UnitId { get; set; }

        /// <summary>
        /// 功能码
        /// </summary>
        public ModbusFunctionCode FunctionCode { get; set; }

        /// <summary>
        /// 数据
        /// <para>功能码相关的数据内容</para>
        /// </summary>
        public byte[] Data { get; set; }
    }

    /// <summary>
    /// Modbus TCP响应
    /// <para>
    /// 用于Modbus TCP协议的响应数据结构。
    /// </para>
    /// </summary>
    public class ModbusTcpResponse
    {
        /// <summary>
        /// 事务标识符
        /// <para>用于请求和响应的匹配</para>
        /// </summary>
        public ushort TransactionId { get; set; }

        /// <summary>
        /// 单元标识符
        /// <para>对应Modbus RTU的从站地址</para>
        /// </summary>
        public byte UnitId { get; set; }

        /// <summary>
        /// 功能码
        /// </summary>
        public ModbusFunctionCode FunctionCode { get; set; }

        /// <summary>
        /// 数据
        /// <para>功能码相关的数据内容</para>
        /// </summary>
        public byte[] Data { get; set; }

        /// <summary>
        /// 异常码
        /// <para>如果响应是异常响应，则包含异常码</para>
        /// </summary>
        public ModbusExceptionCode? ExceptionCode { get; set; }

        /// <summary>
        /// 是否为异常响应
        /// </summary>
        public bool IsException => ExceptionCode.HasValue;
    }
}
