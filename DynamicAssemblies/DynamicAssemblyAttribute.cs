using System;

namespace DynamicAssembly
{

    [global::System.AttributeUsage(AttributeTargets.All, Inherited = false, AllowMultiple = true)]
    public class DynamicAssemblyAttribute : Attribute
    {
        // See the attribute guidelines at 
        //  http://msdn.microsoft.com/library/default.asp?url=/library/en-us/cpgenref/html/cpconusingattributeclasses.asp
        private readonly string _assemblyName;

        public DynamicAssemblyAttribute(string AssemblyName)
        {
            _assemblyName = AssemblyName;
        }

        public string AssemblyName
        {
            get
            {
                return _assemblyName;
            }
        }
    }
}

