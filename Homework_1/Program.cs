using System;

namespace Homework_1
{
    internal class Calculator
    {
        static void Main(string[] args)
        {
            long a, b;
            char q = '+';
            while(q != 'z')
            {
                a = long.Parse(Console.ReadLine());
                b = long.Parse(Console.ReadLine());
                q = Console.ReadLine()[0];

                long result = 0;
                bool isInvalid = false;

                switch (q)
                {
                    case '+':
                        result = a + b;
                        break;
                    case '-':
                        result = a - b;
                        break;
                    case '*':
                        result = a * b;
                        break;
                    case '/':
                        if (b == 0)
                        {
                            Console.WriteLine("Error: Division by ZERO");
                            isInvalid = true;
                            break;
                        }
                        result = a / b;
                        break;
                    case 'z':
                        return;
                    default:
                        isInvalid = true;
                        Console.WriteLine("Error: Unknown operation");
                        break;
                }
                if (!isInvalid)
                {
                    Console.WriteLine($"{a} {q} {b} = {result}");
                }
            }

        }
    }
}