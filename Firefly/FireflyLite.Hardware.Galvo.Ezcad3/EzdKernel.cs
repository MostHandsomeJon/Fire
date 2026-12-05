using System;
using System.Runtime.InteropServices;
using System.Text;

namespace FireflyLite.Hardware.Galvo.Ezcad3
{
    /// <summary>
    /// Ezcad3 SDK错误码
    /// </summary>
    public enum E3_ERR : int
    {
        /// <summary>
        /// 成功
        /// </summary>
        SUCCESS = 0,

        /// <summary>
        /// 执行失败
        /// </summary>
        EXECUTE_FAILED = 1,

        /// <summary>
        /// 无效输入
        /// </summary>
        INVALID_INPUT = 2,

        /// <summary>
        /// 文件打开失败
        /// </summary>
        FILE_OPEN_FAILED = 3,

        /// <summary>
        /// 无处理对象
        /// </summary>
        NO_PROCESSING_ENTITY = 4,

        /// <summary>
        /// EZCAD已运行
        /// </summary>
        EZCAD_RUNNING = 5,

        /// <summary>
        /// 无效的客户ID/授权
        /// </summary>
        INVALID_AUTH = 6,

        /// <summary>
        /// 控制器卡未找到
        /// </summary>
        CARD_NOT_FOUND = 7,

        /// <summary>
        /// 不支持的功能
        /// </summary>
        UNSUPPORTED_FUNCTION = 8,

        /// <summary>
        /// 内存错误
        /// </summary>
        MEMORY_ERROR = 9,

        /// <summary>
        /// 列表已满
        /// </summary>
        LIST_FULL = 10
    }

    /// <summary>
    /// Ezcad3 SDK对象句柄
    /// </summary>
    public struct E3_ID
    {
        /// <summary>
        /// 句柄值（x64为Int64）
        /// </summary>
        private readonly long _value;

        /// <summary>
        /// 无效句柄
        /// </summary>
        public static readonly E3_ID INVALID = new E3_ID(0);

        /// <summary>
        /// 构造函数
        /// </summary>
        public E3_ID(long value)
        {
            _value = value;
        }

        /// <summary>
        /// 隐式转换
        /// </summary>
        public static implicit operator E3_ID(long value) => new E3_ID(value);
        public static implicit operator long(E3_ID id) => id._value;

        /// <summary>
        /// 是否有效
        /// </summary>
        public bool IsValid => _value != 0;
    }

    /// <summary>
    /// Ezcad3 SDK P/Invoke封装
    /// </summary>
    public static class EzdKernel
    {
        private const string DLL_NAME = "Ezcad3kernel.dll";

        #region SDK初始化

        /// <summary>
        /// 初始化SDK
        /// </summary>
        /// <param name="strWorkPath">工作路径</param>
        /// <param name="nFlag">标志</param>
        /// <returns>错误码</returns>
        [DllImport(DLL_NAME, CharSet = CharSet.Ansi, CallingConvention = CallingConvention.Cdecl)]
        public static extern E3_ERR E3_Initial(string strWorkPath, int nFlag);

        /// <summary>
        /// 关闭SDK
        /// </summary>
        /// <returns>错误码</returns>
        [DllImport(DLL_NAME, CallingConvention = CallingConvention.Cdecl)]
        public static extern E3_ERR E3_Close();

        /// <summary>
        /// 禁用初始化提示
        /// </summary>
        /// <returns>错误码</returns>
        [DllImport(DLL_NAME, CallingConvention = CallingConvention.Cdecl)]
        public static extern E3_ERR E3_DisableInitialPrompt();

        #endregion

        #region 板卡控制

        /// <summary>
        /// 获取第一个有效板卡ID
        /// </summary>
        /// <returns>板卡ID</returns>
        [DllImport(DLL_NAME, CallingConvention = CallingConvention.Cdecl)]
        public static extern E3_ID E3_MarkerGetFirstValidId();

        /// <summary>
        /// 获取板卡序列号
        /// </summary>
        /// <param name="idMarker">板卡ID</param>
        /// <param name="Sn">序列号</param>
        /// <returns>错误码</returns>
        [DllImport(DLL_NAME, CallingConvention = CallingConvention.Cdecl)]
        public static extern E3_ERR E3_GetMarkerSN(E3_ID idMarker, ref int Sn);

        /// <summary>
        /// 获取板卡硬件信息
        /// </summary>
        /// <param name="idMarker">板卡ID</param>
        /// <param name="szType">类型</param>
        /// <param name="szVersion">版本</param>
        /// <param name="szFunInfo">功能信息</param>
        /// <param name="szID">ID</param>
        /// <returns>错误码</returns>
        [DllImport(DLL_NAME, CharSet = CharSet.Ansi, CallingConvention = CallingConvention.Cdecl)]
        public static extern E3_ERR E3_MarkerGetHardInfo(E3_ID idMarker, StringBuilder szType, StringBuilder szVersion, StringBuilder szFunInfo, StringBuilder szID);

        /// <summary>
        /// 关闭板卡
        /// </summary>
        /// <param name="idMarker">板卡ID</param>
        /// <returns>错误码</returns>
        [DllImport(DLL_NAME, CallingConvention = CallingConvention.Cdecl)]
        public static extern E3_ERR E3_CloseMarker(E3_ID idMarker);

        #endregion

        #region 对象管理器

        /// <summary>
        /// 创建对象管理器
        /// </summary>
        /// <param name="nUnitType">单位类型</param>
        /// <returns>对象管理器ID</returns>
        [DllImport(DLL_NAME, CallingConvention = CallingConvention.Cdecl)]
        public static extern E3_ID E3_CreateEntMgr(int nUnitType);

        /// <summary>
        /// 释放对象管理器
        /// </summary>
        /// <param name="idEM">对象管理器ID</param>
        /// <returns>错误码</returns>
        [DllImport(DLL_NAME, CallingConvention = CallingConvention.Cdecl)]
        public static extern E3_ERR E3_FreeEntMgr(E3_ID idEM);

        /// <summary>
        /// 设置板卡的对象管理器
        /// </summary>
        /// <param name="idMarker">板卡ID</param>
        /// <param name="idEM">对象管理器ID</param>
        /// <returns>错误码</returns>
        [DllImport(DLL_NAME, CallingConvention = CallingConvention.Cdecl)]
        public static extern E3_ERR E3_MarkerSetEntMgr(E3_ID idMarker, E3_ID idEM);

        #endregion

        #region 文件操作

        /// <summary>
        /// 打开文件到对象管理器
        /// </summary>
        /// <param name="pStrFileName">文件名</param>
        /// <param name="idEM">对象管理器ID</param>
        /// <param name="bAddMode">添加模式</param>
        /// <param name="reserved1">保留参数</param>
        /// <returns>错误码</returns>
        [DllImport(DLL_NAME, CharSet = CharSet.Ansi, CallingConvention = CallingConvention.Cdecl)]
        public static extern E3_ERR E3_OpenFileToEntMgr(string pStrFileName, E3_ID idEM, bool bAddMode, bool reserved1);

        /// <summary>
        /// 保存对象管理器到文件
        /// </summary>
        /// <param name="pStrFileName">文件名</param>
        /// <param name="idEM">对象管理器ID</param>
        /// <param name="bSelectMode">选择模式</param>
        /// <param name="bPreImage">预览图像</param>
        /// <param name="pStrAuthor">作者</param>
        /// <param name="pStrTime">时间</param>
        /// <param name="pStrNotes">备注</param>
        /// <returns>错误码</returns>
        [DllImport(DLL_NAME, CharSet = CharSet.Ansi, CallingConvention = CallingConvention.Cdecl)]
        public static extern E3_ERR E3_SaveEntMgrToFile(string pStrFileName, E3_ID idEM, bool bSelectMode, bool bPreImage, string pStrAuthor, string pStrTime, string pStrNotes);

        #endregion

        #region 标刻执行

        /// <summary>
        /// 标刻对象
        /// </summary>
        /// <param name="idMarker">板卡ID</param>
        /// <param name="idEntMgr">对象管理器ID</param>
        /// <param name="idEnt">对象ID</param>
        /// <param name="nMode">模式</param>
        /// <param name="nReserved1">保留参数1</param>
        /// <param name="nReserved2">保留参数2</param>
        /// <returns>错误码</returns>
        [DllImport(DLL_NAME, CallingConvention = CallingConvention.Cdecl)]
        public static extern E3_ERR E3_MarkerMarkEnt2(E3_ID idMarker, E3_ID idEntMgr, E3_ID idEnt, int nMode, int nReserved1, int nReserved2);

        /// <summary>
        /// 停止标刻
        /// </summary>
        /// <param name="idMarker">板卡ID</param>
        /// <returns>错误码</returns>
        [DllImport(DLL_NAME, CallingConvention = CallingConvention.Cdecl)]
        public static extern E3_ERR E3_MarkerStop(E3_ID idMarker);

        /// <summary>
        /// 切换红光
        /// </summary>
        /// <param name="idMarker">板卡ID</param>
        /// <param name="bOn">是否开启</param>
        /// <returns>错误码</returns>
        [DllImport(DLL_NAME, CallingConvention = CallingConvention.Cdecl)]
        public static extern E3_ERR E3_MarkerSwitchRedLight(E3_ID idMarker, bool bOn);

        /// <summary>
        /// 激光开关
        /// </summary>
        /// <param name="idMarker">板卡ID</param>
        /// <param name="bOn">是否开启</param>
        /// <returns>错误码</returns>
        [DllImport(DLL_NAME, CallingConvention = CallingConvention.Cdecl)]
        public static extern E3_ERR E3_MarkerLaserOn(E3_ID idMarker, bool bOn);

        #endregion

        #region 状态查询

        /// <summary>
        /// 获取板卡状态
        /// </summary>
        /// <param name="idMarker">板卡ID</param>
        /// <param name="nState">状态</param>
        /// <returns>错误码</returns>
        [DllImport(DLL_NAME, CallingConvention = CallingConvention.Cdecl)]
        public static extern E3_ERR E3_MarkerGetState(E3_ID idMarker, ref int nState);

        /// <summary>
        /// 获取激光状态
        /// </summary>
        /// <param name="idMarker">板卡ID</param>
        /// <param name="nState">状态</param>
        /// <returns>错误码</returns>
        [DllImport(DLL_NAME, CallingConvention = CallingConvention.Cdecl)]
        public static extern E3_ERR E3_MarkerGetLaserState(E3_ID idMarker, ref int nState);

        #endregion

        #region 图层管理

        /// <summary>
        /// 添加图层
        /// </summary>
        /// <param name="idEM">对象管理器ID</param>
        /// <param name="strLayerName">图层名称</param>
        /// <returns>图层ID</returns>
        [DllImport(DLL_NAME, CharSet = CharSet.Ansi, CallingConvention = CallingConvention.Cdecl)]
        public static extern E3_ID E3_AddLayer(E3_ID idEM, string strLayerName);

        /// <summary>
        /// 设置当前图层
        /// </summary>
        /// <param name="idEM">对象管理器ID</param>
        /// <param name="idLayer">图层ID</param>
        /// <returns>错误码</returns>
        [DllImport(DLL_NAME, CallingConvention = CallingConvention.Cdecl)]
        public static extern E3_ERR E3_SetCurLayer(E3_ID idEM, E3_ID idLayer);

        #endregion

        // TODO: 后续补充剩余260+个函数
    }
}
