using System.Text;

namespace xNet.AuthClient
{
    public class XENGINE_AUTHORIZE_LOCAL
    {
        public int nPort;
        public StringBuilder tszAddr;
        public AuthAppInfo st_AuthAppInfo;
        public AuthRegInfo st_AuthRegInfo;
        public AuthSerial st_AuthSerial;
        public AuthUserInfo st_AuthUserInfo;

        public XENGINE_AUTHORIZE_LOCAL()
        {
            tszAddr = new StringBuilder(256);
            st_AuthAppInfo = new AuthAppInfo();
            st_AuthRegInfo = new AuthRegInfo();
            st_AuthSerial = new AuthSerial();
            st_AuthUserInfo = new AuthUserInfo();
        }
    }

    public class AuthAppInfo
    {
        public bool bInit;
        public int nExecTime;
        public StringBuilder tszAppName;
        public StringBuilder tszAppVer;

        public AuthAppInfo()
        {
            tszAppName = new StringBuilder(256);
            tszAppVer = new StringBuilder(256);
        }
    }

    public class AuthRegInfo
    {
        public int enHWType;
        public int enRegType;
        public int enSerialType;
        public int enVModeType;
        public int nHasTime;
        public StringBuilder tszCreateTime;
        public StringBuilder tszHardware;
        public StringBuilder tszLeftTime;

        public AuthRegInfo()
        {
            tszCreateTime = new StringBuilder(128);
            tszHardware = new StringBuilder(256);
            tszLeftTime = new StringBuilder(64);
        }
    }

    public class AuthSerial
    {
        public TimeLimit st_TimeLimit;
        public DataLimit st_DataLimit;
        public UNLimit st_UNLimit;

        public AuthSerial()
        {
            st_TimeLimit = new TimeLimit();
            st_DataLimit = new DataLimit();
            st_UNLimit = new UNLimit();
        }
    }

    public class TimeLimit
    {
        public int nTimeCount;
        public StringBuilder tszTimeSerial;

        public TimeLimit()
        {
            tszTimeSerial = new StringBuilder(128);
        }
    }

    public class DataLimit
    {
        public bool bTimeAdd;
        public StringBuilder tszDataSerial;
        public StringBuilder tszDataTime;

        public DataLimit()
        {
            tszDataSerial = new StringBuilder(128);
            tszDataTime = new StringBuilder(128);
        }
    }

    public class UNLimit
    {
        public StringBuilder tszUNLimitSerial;

        public UNLimit()
        {
            tszUNLimitSerial = new StringBuilder(128);
        }
    }

    public class AuthUserInfo
    {
        public StringBuilder tszUserName;
        public StringBuilder tszUserContact;

        public AuthUserInfo()
        {
            tszUserName = new StringBuilder(128);
            tszUserContact = new StringBuilder(128);
        }
    }
}