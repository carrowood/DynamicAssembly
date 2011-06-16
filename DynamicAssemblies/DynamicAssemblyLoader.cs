using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

namespace DynamicAssembly
{
    public static class DynamicAssemblyLoader
    {
        private static log4net.ILog _log = log4net.LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);
        private static Dictionary<string, DynamicAssemblyBase> _loadedAssemblies = new Dictionary<string, DynamicAssemblyBase>();
        private static object _lockObject = new object();

        public static Dictionary<string, DynamicAssemblyBase> Load(string assemblyPath, bool recursive)
        {
            #region Production Debug Warning
            // This will give a false positive if the "Define DEBUG Constant" 
            // option is enabled under project settings for the RELEASE target
#if(DEBUG)
            _log.Warn("This code is compiled with debugging enabled.  This can cause serious degradation of performance.  If this is a production environment, please request a new build that targets the RELEASE configuration.  Executing assembly = " + System.Reflection.Assembly.GetExecutingAssembly().CodeBase);
#endif
            #endregion #region Production Debug Warning

            lock (_lockObject)
            {
                _loadedAssemblies = new Dictionary<string, DynamicAssemblyBase>();
                // load all DLL's that inherit Assembly into an arraylist
                ArrayList foundAssemblyTypes = FindAssembliesInDirectory(assemblyPath, recursive);

                foreach (DynamicAssemblyBase Assembly in foundAssemblyTypes)
                {
                    _loadedAssemblies.Add(Assembly.Name, Assembly);
                    _log.Info("Successfully loaded the \" " + Assembly.Name + "\" Assembly in assembly " + Assembly.GetType().AssemblyQualifiedName + ".");
                }
            }
            return _loadedAssemblies;
        }

        private static ArrayList FindAssembliesInDirectory(string path, bool recursive)
        {
            ArrayList Assemblies = new ArrayList();
            if (!Directory.Exists(path))
            {
                _log.Error("Error loading Dynamic Assemblies.  The specified path does not exist: " + path);
                return Assemblies;
            }

            SearchOption searchOption = SearchOption.TopDirectoryOnly;
            if (recursive) searchOption = SearchOption.AllDirectories;

            string[] files = Directory.GetFiles(path, "*.dll", searchOption);

            foreach (string file in files)
            {
                if (file != Assembly.GetExecutingAssembly().Location)
                {
                    TryLoadingAssembly(file, Assemblies);
                }
            }

            if (Assemblies.Count < 1)
            {
                _log.Warn("No Dynamic Assemblies found in " + path);
            }
            else
            {
                _log.Info("Found " + Assemblies.Count + " Dynamic Assembly(s)");
            }

            return Assemblies;
        }

        private static void TryLoadingAssembly(string path, ArrayList Assemblies)
        {
            try
            {
                int count = 0;
                Assembly asm = System.Reflection.Assembly.LoadFrom(path);
                bool foundAssembly = false;

                foreach (Type typeInAssembly in asm.GetTypes())
                {                        
                        if (typeInAssembly.BaseType.Equals(typeof(DynamicAssemblyBase)))
                        {
                            if (!foundAssembly)
                            {
                                foundAssembly = true;
                                DynamicAssemblyBase Assembly = (DynamicAssemblyBase)Activator.CreateInstance(typeInAssembly);

                                // Now, let's make sure they have the DynamicAssemblyAttribute 
                                // get the custom attributes for this type
                                System.Reflection.MemberInfo info = Assembly.GetType();
                                object[] customAttributes = info.GetCustomAttributes(true);

                                bool attributeExists = false;
                                // Loop through each attribute looking for a DynamicAssemblyAttribute
                                for (int i = 0; i < customAttributes.Length; i++)
                                {
                                    DynamicAssemblyAttribute processAttributes = info.GetCustomAttributes(true).GetValue(i) as DynamicAssemblyAttribute;
                                    if (processAttributes != null)
                                    {
                                        Assembly.Name = processAttributes.AssemblyName;
                                        Assembly.FullPath = path;
                                        Assemblies.Add(Assembly);
                                        attributeExists = true;
                                        count++;
                                        break;
                                    }
                                }

                                if (!attributeExists)
                                {
                                    _log.Warn("Invalid DLL. Type: " + typeInAssembly.Name + " in assembly " + typeInAssembly.FullName + " does not have the expected attributes.  Please notify the development team.");
                                }
                            }
                            else
                            {
                                //Because:
                                //1) How does the config file work?  We would need an appsettings section for each Assembly?
                                //2) It defeats the purpose. 
                                //Also, the loading order appears non-deterministic sowe don't know if the correct one was found.
                                _log.Warn("Multiple types deriving from DynamicAssemblyBase were found in this assembly.  This is not supported.  Only one has been loaded from asm: " + path + ".  Please notify the development team.");
                            }
                        }
                    
                }
                _log.Info("Found " + count + " Dynamic Assemblies embedded in " + asm.Location);
            }
             catch (Exception e)
            {
                if (e.GetType() == typeof(ReflectionTypeLoadException))
                {
                    ReflectionTypeLoadException rtle = e as ReflectionTypeLoadException;
                    Exception[] loadExceptions = rtle.LoaderExceptions;
                    foreach (Exception loadException in loadExceptions)
                    {
                        if (loadException != null)
                        {
                            _log.Error("ReflectionTypeLoadException: Error in trying to load Dynamic Assemblies from " + path, loadException);
                        }
                    }
                }
                else
                {
                    _log.Error("Error in trying to load Dynamic Assemblies from " + path, e);
                }
            }
        }
    }
}

