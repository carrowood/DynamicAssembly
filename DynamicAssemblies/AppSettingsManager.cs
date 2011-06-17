using System.Collections;
using System.Collections.Generic;
using System.Configuration;
using System.Reflection;
using System.IO;
using System.Xml;

namespace DynamicAssembly
{
    //Each Assembly can have it own config file.  It has to have the same name as the Assembly assemly except it ends with ".config'
    //Only the AppSettings sections is handled.
    static class AppSettingsManager
    {
        private static log4net.ILog _log = log4net.LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);

        internal static Dictionary<string, string> Load(string configPath)
        {

            Dictionary<string, string> appSettings = new Dictionary<string, string>();
            DictionarySectionHandler dictionarySectionHandler = new DictionarySectionHandler();

            if (!File.Exists(configPath))
            {
                _log.Warn("Could not find config file for this Assembly: \"" + configPath + "\".");
                return appSettings;
            }

            XmlDocument xmlDoc = new XmlDocument();
            xmlDoc.Load(configPath);

            XmlNodeList xnList = xmlDoc.SelectNodes("/configuration/appSettings");
            if (xnList.Count > 1)
            {
                _log.Warn("There are multiple \"appSettings\" section in the config file for this Assembly: \"" + configPath + "\". Only the first one will be processed.");
                ReadAppsettingsNodeFromConfiguration(appSettings, dictionarySectionHandler, xnList[0]);
            }
            else if (xnList.Count == 1)
            {
                ReadAppsettingsNodeFromConfiguration(appSettings, dictionarySectionHandler, xnList[0]);
                _log.Info("Successfully loaded config file: \"" + configPath + "\".");
            }
            else
            {
                _log.Warn("There is no \"appSettings\" section in the config file for this Assembly: \"" + configPath + "\".");
            }
            return appSettings;
        }  

        private static void ReadAppsettingsNodeFromConfiguration(Dictionary<string, string> appSettings, DictionarySectionHandler dictionarySectionHandler, XmlNode node)
        {
            Hashtable configValuesTemp = (Hashtable)dictionarySectionHandler.Create(null, null, node);
            foreach (object key in configValuesTemp.Keys)
            {
                string sKey = key as string;
                string sValue = configValuesTemp[sKey] as string;

                if (sKey != null)
                {
                    appSettings[sKey] = sValue;
                }
            }
        }
    }
}
