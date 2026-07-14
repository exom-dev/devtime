using System;
using System.Reflection;
using Eto.Drawing;

namespace devtime
{
    public static class IconLoader
    {
        public static Icon? LoadIcon(string filename)
        {
            try
            {
                var assembly = typeof(IconLoader).Assembly;
                foreach (var name in assembly.GetManifestResourceNames())
                {
                    if (name.EndsWith(filename, StringComparison.OrdinalIgnoreCase))
                    {
                        return Icon.FromResource(name, assembly);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error loading icon {filename}: {ex}");
            }
            return null;
        }
    }
}
