using System;

namespace CarCenter
{
    public interface ICar
    {
        string GetDescription();
    }

    public interface IGearboxMechanical { }
    
    public interface IGearboxAutomatic { }

    public interface ICarMechanical { }

    public interface ICarElectric { }

    public abstract class ACar : ICar
    {
        public string Brand { get; protected set; } = "";
        public int Seats { get; protected set; } = 0;
        public string AdditionalInfo { get; protected set; } = "";

        protected ACar(string brand, int seats)
        {
            Brand = brand;
            Seats = seats;
        }
        public bool CanFitPassengers(int n)
        {
            return Seats >= n + 1; // 1 for driver ))
        }
        public virtual string GetDescription()
        {
            string engineType = "NONE";
            string gearboxType = "NONE";

            if (this is ICarElectric)
                engineType = "electric engine";
            else if (this is ICarMechanical)
                engineType = "combustion engine";

            if (this is IGearboxMechanical)
                gearboxType = "mechanincal gearbox";
            else if (this is IGearboxAutomatic)
                gearboxType = "Automatic gearbox";

            return $"{Brand} is a car with {engineType}, {gearboxType}, {Seats} seats; {AdditionalInfo}";
        }
    }

    public abstract class ElectricCar : ACar, ICarElectric
    {
        protected ElectricCar(string brand, int seats) : base(brand, seats) { }
    }

    public abstract class MechanicalCar : ACar, ICarMechanical
    {
       protected MechanicalCar(string brand, int seats) : base(brand, seats) { }
    }

    public class TeslaModelS : ElectricCar, IGearboxAutomatic
    {
        public TeslaModelS() : base("Tesla Model S", 5)
        {
            AdditionalInfo = "Has android onboard";
        }
    }

    public class ToyotaCamry : MechanicalCar, IGearboxAutomatic
    {
        public ToyotaCamry() : base("Toyota Camry", 5)
        {
            AdditionalInfo = "Can 0 to 100 in 8.3 sec";
        }
    }

    public class BMWM3 : MechanicalCar, IGearboxMechanical
    {
        public BMWM3() : base("BMW M3", 4)
        {
            AdditionalInfo = "Max speed is 250 km/h";
        }
    }

    public class LadaVesta : MechanicalCar, IGearboxMechanical
    {
        public LadaVesta() : base("Lada Vesta", 5)
        {
            AdditionalInfo = "Made in Russia !";
        }
    }

    public enum CarType
    {
        Tesla,
        Toyota,
        BMW,
        Lada,
        Null
    }

    public static class CarFactory
    {
        public static ICar CreateCar(CarType type)
        {
            switch (type)
            {
                case CarType.Tesla:
                    return new TeslaModelS();
                case CarType.Toyota:
                    return new ToyotaCamry();
                case CarType.BMW:
                    return new BMWM3();
                case CarType.Lada:
                    return new LadaVesta();
                default:
                    return null;
            }
        }
    }
    internal class Program
    {
        static void Main(string[] args)
        {
            var carMap = new Dictionary<string, CarType>(StringComparer.OrdinalIgnoreCase)
            {
                { "Tesla", CarType.Tesla },
                { "Toyota", CarType.Toyota },
                { "BMW", CarType.BMW },
                { "Lada", CarType.Lada }
            };

            Console.WriteLine("Welcum! This is car info bot");

            while (true)
            {
                Console.Write("Enter car type to get info or \"done\" to exit: ");
                string input = Console.ReadLine();

                if (string.IsNullOrWhiteSpace(input))
                    continue;

                if (input.ToLower() == "done")
                {
                    break;
                }

                if (carMap.TryGetValue(input, out CarType selectedType))
                {
                    ICar car = CarFactory.CreateCar(selectedType);
                    if (car != null)
                    {
                        Console.WriteLine(car.GetDescription());
                    }
                    else
                    {
                        Console.WriteLine("Error while creating car");
                    }
                }
                else
                {
                    Console.WriteLine("Car not found");
                }
                Console.WriteLine();
            }
        }
    }
}