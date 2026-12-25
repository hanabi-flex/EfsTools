using System;

namespace EfsTools
{
    internal class Logger
    {
        public bool HasErrors { get; private set; }

        public void LogInfo(string format, params object[] args)
        {
            //var oldColor = Console.ForegroundColor;
            //Console.ForegroundColor = ConsoleColor.Green;
            WriteLine(format, args);
            //Console.ForegroundColor = oldColor;
        }

        public void LogWarning(string format, params object[] args)
        {
            var oldColor = Console.ForegroundColor;
            Console.ForegroundColor = ConsoleColor.Yellow;
            WriteLine(format, args);
            Console.ForegroundColor = oldColor;
        }

        public void LogError(string format, params object[] args)
        {
            HasErrors = true;
            var oldColor = Console.ForegroundColor;
            Console.ForegroundColor = ConsoleColor.Red;
            WriteLine(format, args);
            Console.ForegroundColor = oldColor;
        }

        private static void WriteLine(string format, object[] args)
        {
            // Messages without arguments are already formatted and may contain braces.
            Console.WriteLine(args.Length == 0 ? format : string.Format(format, args));
        }
    }
}