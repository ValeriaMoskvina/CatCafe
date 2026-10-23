using System.Reflection;
using Xunit;

namespace CatCafe.CatsWorker.UnitTests;

public static class Program
{
    public static int Main(string[] args)
    {
        Console.WriteLine("=================================================");
        Console.WriteLine("Запуск модульных тестов CatCafe.CatsWorker.UnitTests");
        Console.WriteLine("=================================================");

        var testClasses = Assembly.GetExecutingAssembly()
            .GetTypes()
            .Where(t => t.IsClass && !t.IsAbstract && t.Name.EndsWith("Tests"))
            .ToList();

        var passed = 0;
        var failed = 0;

        foreach (var testClass in testClasses)
        {
            Console.WriteLine($"\n[ТЕСТОВЫЙ КЛАСС] {testClass.Name}");
            var instance = Activator.CreateInstance(testClass);

            var factMethods = testClass.GetMethods()
                .Where(m => m.GetCustomAttribute<FactAttribute>() != null && m.GetCustomAttribute<TheoryAttribute>() == null)
                .ToList();

            foreach (var method in factMethods)
            {
                try
                {
                    var result = method.Invoke(instance, null);
                    if (result is Task task)
                    {
                        task.GetAwaiter().GetResult();
                    }

                    Console.ForegroundColor = ConsoleColor.Green;
                    Console.WriteLine($"  [PASS] {method.Name}");
                    Console.ResetColor();
                    passed++;
                }
                catch (TargetInvocationException ex)
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine($"  [FAIL] {method.Name}: {ex.InnerException?.Message ?? ex.Message}");
                    Console.ResetColor();
                    failed++;
                }
            }

            var theoryMethods = testClass.GetMethods()
                .Where(m => m.GetCustomAttribute<TheoryAttribute>() != null)
                .ToList();

            foreach (var method in theoryMethods)
            {
                var inlineDataAttributes = method.GetCustomAttributes<InlineDataAttribute>().ToList();
                foreach (var inlineData in inlineDataAttributes)
                {
                    var parameters = inlineData.GetData(method).First();
                    var paramsStr = string.Join(", ", parameters.Select(p => p?.ToString() ?? "null"));
                    try
                    {
                        var result = method.Invoke(instance, parameters);
                        if (result is Task task)
                        {
                            task.GetAwaiter().GetResult();
                        }

                        Console.ForegroundColor = ConsoleColor.Green;
                        Console.WriteLine($"  [PASS] {method.Name}({paramsStr})");
                        Console.ResetColor();
                        passed++;
                    }
                    catch (TargetInvocationException ex)
                    {
                        Console.ForegroundColor = ConsoleColor.Red;
                        Console.WriteLine($"  [FAIL] {method.Name}({paramsStr}): {ex.InnerException?.Message ?? ex.Message}");
                        Console.ResetColor();
                        failed++;
                    }
                }
            }
        }

        Console.WriteLine("\n-------------------------------------------------");
        if (failed == 0)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"РЕЗУЛЬТАТ: ВСЕ ТЕСТЫ ПРОЙДЕНЫ УСПЕШНО! (Пройдено: {passed}, Провалено: {failed})");
            Console.ResetColor();
            return 0;
        }
        else
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"РЕЗУЛЬТАТ: ЕСТЬ ПРОВАЛЕННЫЕ ТЕСТЫ! (Пройдено: {passed}, Провалено: {failed})");
            Console.ResetColor();
            return 1;
        }
    }
}
