using System;
using System.Collections.Generic;
using ThiccTapeman.FileSystem;
using UnityEngine;

namespace ThiccTapeman.Economy
{
    public class EconomyManager
    {
        private static EconomyManager instance;
        private EconomyData economyData = new EconomyData();

        public static EconomyManager GetInstance()
        {
            if (instance != null) return instance;

            instance = new EconomyManager();
            instance.Load();
            return instance;
        }

        public void AddEconomy(Economy economy)
        {
            if (economy == null) throw new ArgumentNullException(nameof(economy));
            economyData.economies.Add(economy);
        }

        public void RemoveEconomy(Economy economy)
        {
            economyData.economies.Remove(economy);
        }

        /// <summary>Looks up a currency by name and creates it if it doesn't exist yet.</summary>
        /// <param name="name">The name used in the save file.</param>
        /// <returns>The existing currency or a new one with a zero balance.</returns>
        public Economy GetEconomy(string name)
        {
            foreach (Economy economy in economyData.economies)
            {
                if (economy != null && economy.name == name) return economy;
            }

            Economy currency = new Economy { name = name };
            AddEconomy(currency);
            return currency;
        }

        public static void Save()
        {
            FileManager.SaveToFile(GetInstance().economyData, "economy", Application.productName);
        }

        public void Load()
        {
            economyData = FileManager.LoadFromFile<EconomyData>("economy", Application.productName) ?? new EconomyData();
            economyData.economies ??= new List<Economy>();
        }
    }

    [Serializable]
    public class EconomyData : FileData
    {
        public List<Economy> economies = new List<Economy>();
    }

    [Serializable]
    public class Economy
    {
        public string name;
        public float value;
        public float growthRate = 1f;
        public float growthTime = 1f;
        public float growthAmount = 1f;
        public float growthAmountMultiplier = 1f;
        public float supply = 1000000f;
        public float demand;
        public float tradeValue = 1f;
        public float tradeValueMultiplier = 1000000000f;

        [NonSerialized] public Action OnValueChange;

        /// <summary>Updates supply and demand, saves the balance and then notifies listeners.</summary>
        /// <param name="value">The new balance, not the amount to add.</param>
        public void SetValue(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) throw new ArgumentOutOfRangeException(nameof(value));

            float change = value - this.value;
            this.value = value;
            supply -= change;
            demand += change;

            UpdateEconomy();
            EconomyManager.Save();
            OnValueChange?.Invoke();
        }

        public void IncreaseValue(float value)
        {
            SetValue(this.value + value);
        }

        public void DecreaseValue(float value)
        {
            SetValue(this.value - value);
        }

        public void UpdateEconomy()
        {
            tradeValue = demand > 0f && supply > 0f ? demand / supply * tradeValueMultiplier : 0f;
        }

        public float GetValue()
        {
            return value;
        }
    }
}
