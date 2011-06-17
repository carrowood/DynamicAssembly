using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;

namespace DynamicAssembly
{
    public abstract class DynamicAssemblyBase
    {
        private static log4net.ILog _log = log4net.LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);
        private string _name = string.Empty;
        private string _path = string.Empty;

        private Dictionary<string, string> _appSettings = new Dictionary<string, string>();
        private bool _initialized = false;

        public string Name
        {
            get
            {
                return _name;
            }
            internal set
            {
                if (_name == string.Empty)
                {
                    _name = value;
                }
                else
                {
                    throw new Exception("The name for this Assembly has already been set.  It should not be set in application code but when it is first initialized.");
                }
            }
        }

        public string FullPath
        {
            get
            {
                return _path;
            }
            internal set
            {
                _path = value;
            }
        }

        public Dictionary<string, string> AppSettings
        {
            get
            {
                if (!_initialized) Init();
                return _appSettings;
            }
        }

        private void Init()
        {
            string configPath = this.FullPath + ".config";
            _appSettings = AppSettingsManager.Load(configPath);
        }
    }
}
