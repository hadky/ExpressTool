using System;

namespace xNet.Helper
{
    public class CommandParser
    {
        /// <summary>
        ///     输出用法
        /// </summary>
        /// <param name="cds"></param>
        public static void ShowUsage(params ICommandDescriptor[] cds)
        {
            var foregroundColor = Console.ForegroundColor;
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine(@"帮助");
            Console.WriteLine();
            var num = 1;
            for (var i = 0; i < cds.Length; i++)
            {
                var commandDescriptor = cds[i];
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine(@"功能" + num);
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine($"用法描述: {commandDescriptor.Description}");
                Console.WriteLine();
                num++;
            }
            Console.ForegroundColor = foregroundColor;
            Console.WriteLine(@"按任意键结束...");
            Console.ReadKey();
        }

        /// <summary>
        /// </summary>
        /// <param name="args"></param>
        /// <param name="defaultAction"></param>
        /// <param name="cds"></param>
        public static void DispatchCommands(string[] args, Action<string[]> defaultAction,
            params ICommandDescriptor[] cds)
        {
            Function.IgnoreException(() =>
            {
                defaultAction?.Invoke(args);
            });

            Function.ExitIfException(delegate
            {
                var cds2 = cds;

                foreach (var cd in cds2)
                {
                    if (!cd.Check(args)) continue;
                    var cd1 = cd;
                    Function.ExitIfException(() => cd1.Run(args), cd.PromoteIfError, -1);
                    return;
                }
                ShowUsage(cds);
            }, true, -1);
        }

        public class ArgumentsCommandDescriptor : ICommandDescriptor
        {
            public ArgumentsCommandDescriptor(string name, Action<Arguments> action, string description, int length = -1,
                bool promoteIfError = true)
            {
                Name = name;
                PromoteIfError = promoteIfError;
                Description = description;
                Action = action;
                Length = length;
            }

            public int Length { get; }
            public Action<Arguments> Action { get; }
            public string Description { get; }
            public string Name { get; }
            public bool PromoteIfError { get; }

            public bool Check(string[] args)
            {
                bool result;
                if (Length != -1)
                {
                    var arguments = new Arguments(args);
                    if (Length != arguments.Args.Length)
                    {
                        result = false;
                        return result;
                    }
                }
                result = args.Length >= 1 && args[0] == Name;
                return result;
            }

            public void Run(string[] args)
            {
                Action(new Arguments(args));
            }
        }

        public class ArrayCommandDescriptor : ICommandDescriptor
        {
            public ArrayCommandDescriptor(string name, Action<string[]> action, int length = -1,
                bool promoteIfError = true)
            {
                Name = name;
                Action = action;
                PromoteIfError = promoteIfError;
                Description = "无";
                Length = length;
            }

            /// <summary>
            ///     Cmd传参列表
            /// </summary>
            /// <param name="name">参数名</param>
            /// <param name="action">执行动作</param>
            /// <param name="description">描述</param>
            /// <param name="length"></param>
            /// <param name="promoteIfError"></param>
            public ArrayCommandDescriptor(string name, Action<string[]> action, string description, int length = -1,
                bool promoteIfError = true)
            {
                Name = name;
                Action = action;
                PromoteIfError = promoteIfError;
                Description = description;
                Length = length;
            }

            public Action<string[]> Action { get; }
            public int Length { get; }
            public string Name { get; }
            public bool PromoteIfError { get; }
            public string Description { get; }

            public virtual bool Check(string[] args)
            {
                return (Length == -1 || Length == args.Length) && args.Length >= 1 && args[0] == Name;
            }

            public virtual void Run(string[] args)
            {
                Action(args);
            }
        }

        /// <summary>
        ///     命令行任务接口
        /// </summary>
        public interface ICommandDescriptor
        {
            /// <summary>
            ///     描述
            /// </summary>
            string Description { get; }

            /// <summary>
            ///     任务中
            /// </summary>
            string Name { get; }

            /// <summary>
            ///     输出错误
            /// </summary>
            bool PromoteIfError { get; }

            /// <summary>
            ///     参数正确性检查（必需要参数）
            /// </summary>
            /// <param name="args"></param>
            /// <returns></returns>
            bool Check(string[] args);

            /// <summary>
            ///     运行
            /// </summary>
            /// <param name="args"></param>
            void Run(string[] args);
        }
    }
}