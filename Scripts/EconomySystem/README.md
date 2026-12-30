# Economy

`EconomyManager.GetInstance().GetEconomy("Coins")` gives you the saved currency or creates it the first time you ask

Use `SetValue`, `IncreaseValue` or `DecreaseValue` to update it. They save the change before calling `OnValueChange`
