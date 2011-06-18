using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;

namespace DynamicAssembly
{
    public abstract class DynamicAssembly
    {
        private static log4net.ILog _log = log4net.LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);
        private string _name = string.Empty;
        private string _path = string.Empty;

        private Dictionary<string, string> _appSettings = new Dictionary<string, string>();
        private Assembly _assembly = null;

        private bool _initialized = false;

        public virtual string Name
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

        public Assembly Assembly
        {
            get
            {
                return _assembly;  //this should be whatever is ineriting from this
            }
            internal set
            {
                _assembly = value;
            }
        }

        public virtual Dictionary<string, string> AppSettings
        {
            get
            {
                if (!_initialized) Init();
                return _appSettings;
            }
        }

        internal void Init()
        {
            string configPath = this.Assembly.Location + ".config";
            try
            {
                _appSettings = AppSettingsManager.Load(configPath);
                _initialized = true;
            }
            catch (Exception ex)
            {
                _log.Error("An exception occurred while loading the configuration from " + configPath, ex);
            }
        }
    }
}
