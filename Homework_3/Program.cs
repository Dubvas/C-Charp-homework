﻿using System;
using System.Collections.Generic;

public interface IEntity
{
    int Id { get; }
}

public class Repository<T> where T : IEntity
{
    private readonly Dictionary<int, T> _storage = new();

    public void Add(T item)
    {
        if (item == null)
            throw new ArgumentNullException(nameof(item));
        
        if (_storage.ContainsKey(item.Id))
            throw new InvalidOperationException($"Element with Id {item.Id} already exists");
        
        _storage[item.Id] = item;
    }

    public bool Remove(int id)
    {
        return _storage.Remove(id);
    }

    public T? GetById(int id)
    {
        _storage.TryGetValue(id, out var result);
        return result;
    }

    public IReadOnlyList<T> GetAll()
    {
        return new List<T>(_storage.Values);
    }

    public int Count
    {
        get { return _storage.Count; }
    }

    public IReadOnlyList<T> Find(Predicate<T> predicate)
    {
        if (predicate == null)
            throw new ArgumentNullException(nameof(predicate));
        
        var result = new List<T>();
        foreach (var item in _storage.Values)
        {
            if (predicate(item))
                result.Add(item);
        }
        return result;
    }
}

public class Product : IEntity
{
    public int Id { get; set; }
    public string Name { get; set; }
    public decimal Price { get; set; }

    public Product(int id, string name, decimal price)
    {
        Id = id;
        Name = name;
        Price = price;
    }

    public override string ToString()
    {
        return "Product(Id=" + Id + ", Name='" + Name + "', Price=" + Price.ToString("C") + ")";
    }
}

public class User : IEntity
{
    public int Id { get; set; }
    public string Username { get; set; }
    public string Email { get; set; }

    public User(int id, string username, string email)
    {
        Id = id;
        Username = username;
        Email = email;
    }

    public override string ToString()
    {
        return "User(Id=" + Id + ", Username='" + Username + "', Email='" + Email + "')";
    }
}


public static class CollectionUtils
{
    public static List<T> Distinct<T>(List<T> source)
    {
        if (source == null)
        {
            throw new ArgumentNullException("No source list");
        }
        
        var result = new List<T>();
        var seen = new HashSet<T>();
        
        foreach (var item in source)
        {
            if (seen.Add(item))
            {
                result.Add(item);
            }
        }
        
        return result;
    }

    public static Dictionary<TKey, List<TValue>> GroupBy<TValue, TKey>(
        List<TValue> source,
        Func<TValue, TKey> keySelector) where TKey : notnull
    {
        if (source == null)
        {
            throw new ArgumentNullException("No source list");
        }
        if (keySelector == null)
        {
            throw new ArgumentNullException("No keySelector");
        }
        
        var result = new Dictionary<TKey, List<TValue>>();
        
        foreach (var item in source)
        {
            var key = keySelector(item);
            
            if (!result.ContainsKey(key))
            {
                result[key] = new List<TValue>();
            }
            
            result[key].Add(item);
        }
        
        return result;
    }

    public static Dictionary<TKey, TValue> Merge<TKey, TValue>(
        Dictionary<TKey, TValue> first,
        Dictionary<TKey, TValue> second,
        Func<TValue, TValue, TValue> conflictResolver) where TKey : notnull
    {
        if (first == null)
        {
            throw new ArgumentNullException("No first dict");
        }
        if (second == null)
        {
            throw new ArgumentNullException("No second dict");
        }
        if (conflictResolver == null)
        {
            throw new ArgumentNullException("No conflictResolver");
        }
        
        var result = new Dictionary<TKey, TValue>(first);
        
        foreach (KeyValuePair<TKey, TValue> p in second)
        {
            if (result.ContainsKey(p.Key))
            {
                TValue currValue = result[p.Key];
                result[p.Key] = conflictResolver(currValue, p.Value);
            }
            else
            {
                result[p.Key] = p.Value;
            }
        }
        
        return result;
    }

    public static T MaxBy<T, TKey>(List<T> source, Func<T, TKey> selector)
        where TKey : IComparable<TKey>
    {
        if (source == null)
        {
            throw new ArgumentNullException("No source list");
        }
        if (source.Count == 0)
        {
            throw new InvalidOperationException("Collection is empty");
        }
        if (selector == null)
        {
            throw new ArgumentNullException("No selector");
        }
        
        var maxItem = source[0];
        var maxValue = selector(maxItem);
        
        for (int i = 1; i < source.Count; i++)
        {
            var currValue = selector(source[i]);
            if (currValue.CompareTo(maxValue) > 0)
            {
                maxValue = currValue;
                maxItem = source[i];
            }
        }
        
        return maxItem;
    }
}

class Program
{
    static void Main(string[] args)
    {
        Console.WriteLine("Testing task 1");
        TestRepository();
        
        Console.WriteLine("Testing task 2");
        TestCollectionUtils();
        
        Console.WriteLine("All tests passed !!");
    }

    static void TestRepository()
    {
        var productRepo = new Repository<Product>();
        Console.WriteLine("Repository initialized");
        
        var laptop = new Product(1, "Laptop", 1500m);
        var mouse = new Product(2, "Mouse", 25m);
        var keyboard = new Product(3, "Keyboard", 150m);
        var monitor = new Product(4, "Monitor", 300m);
        
        productRepo.Add(laptop);
        productRepo.Add(mouse);
        productRepo.Add(keyboard);
        productRepo.Add(monitor);
        
        Console.WriteLine($"Products added: {productRepo.Count} out of 4");
        Console.WriteLine("List of products:");
        var i = 1;
        foreach (var p in productRepo.GetAll())
        {
            Console.WriteLine($"{i}) {p.ToString()}");
        }
        
        var found = productRepo.GetById(2);
        if(found == null)
        {
            throw new Exception("Test failed");
        }
        Console.WriteLine("GetById(2): " + found.ToString());

        Console.WriteLine("Products above $1000:");
        var expensive = productRepo.Find(delegate(Product p) { return p.Price > 1000; });
        i = 1;
        foreach (var p in expensive)
        {
            Console.WriteLine($"{i}) {p.ToString()}");
        }
        
        Console.WriteLine("Trying to add duplicate(Id=1):");
        try
        {
            productRepo.Add(new Product(1, "Duplicate", 999m));
            Console.WriteLine("ERROR: No exception thrown!");
        }
        catch (InvalidOperationException ex)
        {
            Console.WriteLine("OK: Exception: " + ex.Message);
        }
        
        Console.WriteLine("Remove(3): " + productRepo.Remove(3).ToString());
        Console.WriteLine("Remove(999): " + productRepo.Remove(999).ToString());
        Console.WriteLine("Remaining products: " + productRepo.Count);
        

        Console.WriteLine("Repository of Users:");
        var userRepo = new Repository<User>();
        
        userRepo.Add(new User(1, "alice", "alice@example.com"));
        userRepo.Add(new User(2, "bob", "bob@example.com"));
        userRepo.Add(new User(3, "zov", "zov@mail.ru"));
        
        Console.WriteLine("All users:");
        i = 1;
        foreach (var u in userRepo.GetAll())
        {
            Console.WriteLine($"{i}) {u.ToString()}");
        }
        Console.WriteLine("Users with 'o' in name:");
        var withO = userRepo.Find(delegate(User u) { return u.Username.Contains('o'); });
        i = 1;
        foreach (var u in withO)
        {
            Console.WriteLine($"{i}) {u.ToString()}");
        }
    }

    static void TestCollectionUtils()
    {
        Console.WriteLine("Distinct<T>:");
        var numbers = new List<int> { 1, 3, 2, 2, 5, 1, 4, 3 };
        Console.WriteLine($"Source: [{ListToString(numbers)}]");
        var distNum = CollectionUtils.Distinct(numbers);
        Console.WriteLine($"No duplicates: [{ListToString(distNum)}]");
        
        var words = new List<string> { "zov", "babah", "zov", "che", "baboom", "s" };
        Console.WriteLine($"Source: [{ListToString(words)}]");
        var distWords = CollectionUtils.Distinct(words);
        Console.WriteLine($"No duplicates: [{ListToString(distWords)}]");
        
        Console.WriteLine("GroupBy<TValue, TKey>(by lenght):");
        var grouped = CollectionUtils.GroupBy(words, delegate(string w) { return w.Length; });
        foreach (KeyValuePair<int, List<string>> g in grouped)
        {
            Console.WriteLine($"Length {g.Key} [{ListToString(g.Value)}]");
        }
        
        Console.WriteLine("Merge<TKey, TValue>:");
        var dict1 = new Dictionary<string, int>();
        dict1["apple"] = 3;
        dict1["banana"] = 2;
        dict1["cherry"] = 1;
        
        var dict2 = new Dictionary<string, int>();
        dict2["apple"] = 2;
        dict2["banana"] = 1;
        dict2["date"] = 4;
        
        Console.WriteLine("Dict 1: " + DictToString(dict1));
        Console.WriteLine("Dict 2: " + DictToString(dict2));
        
        var merged = CollectionUtils.Merge(dict1, dict2, delegate(int v1, int v2) { return v1 + v2; });
        Console.WriteLine("Merged dict (sum): " + DictToString(merged));
        
        Console.WriteLine("MaxBy<T, TKey>:");
        var products = new List<Product>();
        products.Add(new Product(1, "Laptop", 1500m));
        products.Add(new Product(2, "Mouse", 25m));
        products.Add(new Product(3, "Keyboard", 150m));
        products.Add(new Product(4, "Monitor", 300m));
        
        var mostExpensive = CollectionUtils.MaxBy(products, delegate(Product p) { return p.Price; });
        Console.WriteLine(mostExpensive.ToString());
        
        Console.WriteLine("MaxBy on empty list:");
        try
        {
            CollectionUtils.MaxBy(new List<Product>(), delegate(Product p) { return p.Price; });
        }
        catch (InvalidOperationException ex)
        {
            Console.WriteLine("OK: Exception: " + ex.Message);
        }
    }
    
    static string ListToString<T>(List<T> list)
    {
        var parts = new List<string>();
        foreach (var x in list)
        {
            parts.Add(x.ToString());
        }
        return string.Join(", ", parts);
    }
    static string DictToString<TKey, TValue>(Dictionary<TKey, TValue> dict)
    {
        var parts = new List<string>();
        foreach (KeyValuePair<TKey, TValue> p in dict)
        {
            parts.Add($"{p.Key.ToString()} : {p.Value.ToString()}");
        }
        return "{" + string.Join(", ", parts) + "}";
    }
}