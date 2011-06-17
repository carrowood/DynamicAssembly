using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;
using DA=DynamicAssembly;

namespace TestClient
{
    class Program
    {
        private static log4net.ILog _log = log4net.LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);

        static void Main(string[] args)
        {

            _log.Debug("Application started");
            DirectoryInfo dir = new DirectoryInfo(@"..\..\..\deploy\");
            LoadAssemblies(dir);

            Console.WriteLine("Press any key to RELOAD... Add Dlls or change config files now if you like.");
            Console.ReadKey();
            LoadAssemblies(dir);

            Console.WriteLine("Press any key to continue...");
            Console.ReadKey();
        }

        private static void LoadAssemblies(DirectoryInfo dir)
        {
            Dictionary<string, DA.DynamicAssembly> assemblies = DA.DynamicAssemblyLoader.Load(dir.FullName, true);
            foreach (string AssemblyName in assemblies.Keys)
            {
                DA.DynamicAssembly Assembly = assemblies[AssemblyName];
                Dictionary<string, string> appSettings = Assembly.AppSettings;
                _log.Info(Environment.NewLine);
                foreach (string key in appSettings.Keys)
                {
                    string value = appSettings[key];
                    _log.Debug("Found appSetting \"" + key + "\" with value \"" + value + "\" in Assembly \"" + Assembly.Name + "\"");
                }
                _log.Info(Environment.NewLine);
            }
        }
    }
}
