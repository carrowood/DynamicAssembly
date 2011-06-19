using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using DA = DynamicAssembly;

// General Information about an assembly is controlled through the following 
// set of attributes. Change these attribute values to modify the information
// associated with an assembly.
[assembly: AssemblyTitle("TestAssemblyBravo")]
[assembly: AssemblyDescription("")]
[assembly: AssemblyConfiguration("")]
[assembly: AssemblyCompany("")]
[assembly: AssemblyProduct("TestAssemblyBravo")]
[assembly: AssemblyCopyright("Copyright ©  2011")]
[assembly: AssemblyTrademark("")]
[assembly: AssemblyCulture("")]

// Setting ComVisible to false makes the types in this assembly not visible 
// to COM components.  If you need to access a type in this assembly from 
// COM, set the ComVisible attribute to true on that type.
[assembly: ComVisible(false)]

// The following GUID is for the ID of the typelib if this project is exposed to COM
[assembly: Guid("68188f77-2388-4fb6-9619-388795da1810")]

// Version information for an assembly consists of the following four values:
//
//      Major Version
//      Minor Version 
//      Build Number
//      Revision
//
// You can specify all the values or you can default the Build and Revision Numbers 
// by using the '*' as shown below:
// [assembly: AssemblyVersion("1.0.*")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

//You shold really never have more than one of these per assembly.  I have more here for "dirty" testing.
[assembly: DA.DynamicAssemblyAttribute("TestAssemblyBravo1")]
[assembly: DA.DynamicAssemblyAttribute("TestAssemblyBravo2")]
[assembly: DA.DynamicAssemblyAttribute("TestAssemblyBravo3")]