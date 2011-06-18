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
        private static object _lockObject = new object();

        public static Dictionary<string, DynamicAssembly> Load(string assemblyPath, bool recursive)
        {
            #region Production Debug Warning
            // This will give a false positive if the "Define DEBUG Constant" 
            // option is enabled under project settings for the RELEASE target
#if(DEBUG)
            _log.Warn("This code is compiled with debugging enabled.  This can cause serious degradation of performance.  If this is a production environment, please request a new build that targets the RELEASE configuration.  Executing assembly = " + System.Reflection.Assembly.GetExecutingAssembly().CodeBase);
#endif
            #endregion #region Production Debug Warning

            Dictionary<string, DynamicAssembly> loadedAssemblies = new Dictionary<string, DynamicAssembly>();
            lock (_lockObject)
            {
                // load all DLL's that inherit from DynamicAssembly into an arraylist
                ArrayList foundAssemblyTypes = FindAssembliesInDirectory(assemblyPath, recursive);

                foreach (DynamicAssembly dynamicAssembly in foundAssemblyTypes)
                {
                    loadedAssemblies.Add(dynamicAssembly.Name, dynamicAssembly);
                    _log.Info("Successfully loaded the \"" + dynamicAssembly.Name + "\" Assembly in assembly " + dynamicAssembly.GetType().AssemblyQualifiedName + ".");
                    dynamicAssembly.Init();
                }

                if (loadedAssemblies.Count > 0)
                {
                    _log.Info("Successfully loaded " + loadedAssemblies.Count + "\" Dynamic Assemblies");
                }
                else
                {
                    _log.Error("No Dynamic Assemblies were found!");
                }
            }
            return loadedAssemblies;
        }

        private static ArrayList FindAssembliesInDirectory(string path, bool recursive)
        {
            _log.Debug("Looking for Dynamic Assemblies in " + path);
            ArrayList dynamicAssemblies = new ArrayList();
            if (!Directory.Exists(path))
            {
                _log.Error("Error loading Dynamic Assembly.  The specified path does not exist: " + path);
                return dynamicAssemblies;
            }

            SearchOption searchOption = SearchOption.TopDirectoryOnly;
            if (recursive) searchOption = SearchOption.AllDirectories;

            string[] files = Directory.GetFiles(path, "*.dll", searchOption);

            _log.Debug("DLL's found: " + files.Length);
            foreach (string file in files)
            {
                if (file != Assembly.GetExecutingAssembly().Location)
                {
                    TryLoadingDynamicAssembly(file, dynamicAssemblies);
                }
                else
                {
                    _log.Debug("Skipping " + file);
                }
            }
            return dynamicAssemblies;
        }

        private static void TryLoadingDynamicAssembly(string path, ArrayList assemblies)
        {
            try
            {
                Assembly asm = System.Reflection.Assembly.LoadFrom(path);
                DynamicAssemblyAttribute processAttributes = GetDynamicAssemblyAttribute(asm);
                if (processAttributes != null)
                {
                    _log.Debug("Found DynamicAssemblyAttribute in:  " + path);
                    DynamicAssembly dynamicAssembly = FindDynamicAssemblyType(asm);
                    if (dynamicAssembly != null)
                    {
                        dynamicAssembly.Name = processAttributes.AssemblyName;
                        dynamicAssembly.Assembly = asm;
                        assemblies.Add(dynamicAssembly);
                    }
                    else
                    {
                        _log.Debug("Skipping; Not a Dynamic Assembly (Missing DynamicAssembly type):  " + path);
                    }
                }
                else
                {
                    _log.Debug("Skipping; Not a Dynamic Assembly (Missing DynamicAssemblyAttribute):  " + path);
                }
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
                            _log.Error("ReflectionTypeLoadException: Error in trying to load Dynamic Assembly from " + path, loadException);
                        }
                    }
                }
                else
                {
                    _log.Error("Error in trying to load Dynamic Assembly from " + path, e);
                }
            }
        }
        private static DynamicAssembly FindDynamicAssemblyType(Assembly assembly)
        {
            DynamicAssembly dynamicAssembly = null;
            foreach (Type type in assembly.GetTypes())
            {
                if (dynamicAssembly == null)
                {
                    if (ContainsDynamicAssemblyTypeRecursively(type))
                    {
                        dynamicAssembly = (DynamicAssembly)Activator.CreateInstance(type);
                        _log.Debug("Found DynamicAssembly type defined in in " + assembly.Location);
                    }
                }
                else if (ContainsDynamicAssemblyTypeRecursively(type))
                {
                    //Because:
                    //1) How does the config file work?  We would need an appsettings section for each Assembly?
                    //2) It defeats the purpose. 
                    //Also, the loading order appears non-deterministic sowe don't know if the correct one was found.
                    _log.Warn("Multiple types deriving from DynamicAssembly were found in this assembly.  This is not supported.  Only one has been loaded from asm: " + assembly.Location + ".  Please notify the development team.");
                }
            }
            return dynamicAssembly;
        }

        private static bool ContainsDynamicAssemblyTypeRecursively(Type type)
        {
            if (type.BaseType.Equals(typeof(DynamicAssembly)))
            {
                return true;
            }
            else
            {
                if (type.BaseType != null)
                {
                    return ContainsDynamicAssemblyTypeRecursively(type.BaseType);  //recursion
                }
            }
            return false;
        }

        private static DynamicAssemblyAttribute GetDynamicAssemblyAttribute(Assembly asm)
        {
            object[] dynamicAssemblyAttributes = asm.GetCustomAttributes(typeof(DynamicAssemblyAttribute), true);

            if (dynamicAssemblyAttributes.Length > 1)
            {
                _log.Warn("Found more than 1 DynamicAssemblyAttribute in: " + asm.Location + ".  Each Dynamic Assembly should have only one or the results may be unpredictable.");
                return dynamicAssemblyAttributes[0] as DynamicAssemblyAttribute;
            }
            else if (dynamicAssemblyAttributes.Length == 1)
            {
                return dynamicAssemblyAttributes[0] as DynamicAssemblyAttribute;
            }
            return null;
        }
    }
}

