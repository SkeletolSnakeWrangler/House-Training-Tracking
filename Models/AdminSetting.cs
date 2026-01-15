using System;
using System.Collections.Generic;

namespace house_training_tracking.Models;

public class AdminSetting
{
    public int Id { get; set; }

    public string Key { get; set; } = null!;

    public string Value { get; set; } = null!;
}
