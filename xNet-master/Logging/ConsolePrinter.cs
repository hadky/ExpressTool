using System;
using System.Collections.Generic;
using System.Threading;
using Amib.Threading;
using xEngine;
using xNet.Helper;

namespace xNet.Logging
{
    /// <summary>
    ///     控制台日志
    /// </summary>
    public class ConsolePrinter : IPrinter
    { 
        private readonly ConsoleColor _color;  
        public ConsolePrinter(ConsoleColor color = (ConsoleColor) 15)
        {
            _color = color; 
        } 
        public void PrintLine(string msg)
        {
            lock (this)
            {
                if (ConsoleControl.IsShow)
                {
                    Function.IgnoreException(() =>
                    {
                        var foregroundColor = Console.ForegroundColor;
                        Console.ForegroundColor = _color;
                        Console.WriteLine(msg);
                        Console.ForegroundColor = foregroundColor;
                        // Thread.Sleep(1);
                    });
                }
            }
           
        }

     
    }
}