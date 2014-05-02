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

        public static List<DynamicAssembly> Load(string assemblyPath, bool recursive)
        {
            #region Production Debug Warning
            // This will give a false positive if the "Define DEBUG Constant" 
            // option is enabled under project settings for the RELEASE target
#if(DEBUG)
            _log.Warn("This code is compiled with debugging enabled.  This can cause serious degradation of performance.  If this is a production environment, please request a new build that targets the RELEASE configuration.  Executing assembly = " + System.Reflection.Assembly.GetExecutingAssembly().CodeBase);
#endif
            #endregion #region Production Debug Warning

            List<DynamicAssembly> loadedAssemblies = new List<DynamicAssembly>();
            lock (_lockObject)
            {
                // load all DLL's that inherit from DynamicAssembly into an arraylist
                ArrayList foundAssemblyTypes = FindAssembliesInDirectory(assemblyPath, recursive);

                foreach (DynamicAssembly dynamicAssembly in foundAssemblyTypes)
                {
                    loadedAssemblies.Add(dynamicAssembly);
                    _log.Info("Successfully loaded the \"" + dynamicAssembly.Name + "\" Assembly in assembly " + dynamicAssembly.GetType().AssemblyQualifiedName + ".");
                    dynamicAssembly.Init();
                }

                if (loadedAssemblies.Count > 0)
                {
                    _log.Info("Successfully loaded " + loadedAssemblies.Count + " Dynamic Assemblies");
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
                //http://blogs.msdn.com/b/suzcook/archive/2003/05/29/57143.aspx

                //Throws exception loading second version
                //AssemblyName an = AssemblyName.GetAssemblyName(path);
                //Assembly asm = System.Reflection.Assembly.Load(an);

                //silently uses the identity already loaded in the case of multiple versions
                //Assembly asm = System.Reflection.Assembly.LoadFrom(path); 

                Assembly asm = System.Reflection.Assembly.LoadFile(path);


                DynamicAssemblyAttribute attribute = FindCustomAttribute(asm, typeof(DynamicAssemblyAttribute)) as DynamicAssemblyAttribute;
                if (attribute != null)
                {
                    _log.Debug("Found DynamicAssemblyAttribute in:  " + path);
                    DynamicAssembly dynamicAssembly = FindTypeInAssembly(asm, typeof(DynamicAssembly)) as DynamicAssembly;
                    if (dynamicAssembly != null)
                    {
                        dynamicAssembly.Name = attribute.AssemblyName;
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
            catch (ReflectionTypeLoadException ex)
            {
                Exception[] loadExceptions = ex.LoaderExceptions;
                foreach (Exception loadException in loadExceptions)
                {
                    if (loadException != null)
                    {
                        _log.Error("ReflectionTypeLoadException: Error in trying to load Dynamic Assembly from " + path, loadException);
                    }
                }
            }
            catch (Exception e)
            {
                _log.Error("Error in trying to load Dynamic Assembly from " + path, e);
            }
        }

        public static bool ContainsInterface(Assembly assembly, string interfaceName)
        {
            foreach (Type type in assembly.GetTypes())
            {
                if (ContainsInterface(type, interfaceName))
                {
                    return true;
                }
            }
            return false;
        }

        public static bool ContainsInterface(Type typeToSearch, string interfaceName)
        {
            //is the type passed in the Interface we are looking for?
            if (typeToSearch.FullName.ToUpper() == interfaceName.ToUpper())
            {
                return true;
            }
            //no, so lets get all interfaces that it contains
            foreach (var type in typeToSearch.GetInterfaces())
            {
                //is this the Interface we are looking for?
                if (type.FullName.ToUpper() == interfaceName.ToUpper())
                {
                    return true;
                }
                //if not, then does it contain the Interface we are looking for?
                else if (type.GetInterface(interfaceName, true) != null)
                {
                    return true;
                }
            }
            return false;
        }

        public static object FindTypeInAssembly(Assembly assembly, Type typeToFind)
        {
            object o = null;

            foreach (Type type in assembly.GetTypes())
            {
                if (o == null) //meaning we haven't fount it yet
                {
                    if (ContainsTypeRecursively(type, typeToFind))
                    {
                        o = Activator.CreateInstance(type);
                        _log.Debug("Found " + typeToFind.Name + " type defined in in " + assembly.Location);
                    }
                }
                else if (ContainsTypeRecursively(type, typeToFind))
                {
                    //Because:
                    //1) How does the config file work?  We would need an appsettings section for each Assembly?
                    //2) It defeats the purpose. 
                    //Also, the loading order appears non-deterministic sowe don't know if the correct one was found.
                    _log.Warn("Multiple types deriving from " + typeToFind.Name + " were found in this assembly.  This is not supported.  Only one has been loaded from asm: " + assembly.Location + ".  Please notify the development team.");
                }
            }
            return o;
        }

        private static bool ContainsTypeRecursively(Type typeToSearch, Type typeToFind)
        {
            if (typeToSearch.BaseType!=null && typeToSearch.BaseType.Equals(typeToFind))
            {
                return true;
            }
            else
            {
                if (typeToSearch.BaseType != null)
                {
                    return ContainsTypeRecursively(typeToSearch.BaseType, typeToFind);  //recursion
                }
            }
            return false;
        }

        public static object FindCustomAttribute(Assembly asm, Type customAttributeType)
        {
            object[] dynamicAssemblyAttributes = asm.GetCustomAttributes(customAttributeType, true);

            if (dynamicAssemblyAttributes.Length > 1)
            {
                _log.Warn("Found more than 1 " + customAttributeType.Name + " in: " + asm.Location + ".  Each Assembly should have only one or the results may be unpredictable.");
                return dynamicAssemblyAttributes[0];
            }
            else if (dynamicAssemblyAttributes.Length == 1)
            {
                return dynamicAssemblyAttributes[0];
            }
            return null;
        }
    }
}

