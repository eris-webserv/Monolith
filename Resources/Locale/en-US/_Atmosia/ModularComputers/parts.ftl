spartan-toggle-power = Toggle Power

spartan-memory-examine = This module provides {$capacity} of memory.
spartan-cpu-examine = This module provides an internal clockrate of {$clockrate}
spartan-disk-examine-empty = The data indicator light is off; it doesn't have anything on it.
spartan-disk-examine-written = The data indicator light is on; this disk has something written on it.

spartan-motherboard-cpu = There is a CPU inserted. The inserted module provides speeds of {$clockrate}.
spartan-motherboard-cpu-empty = There is no CPU inserted.
spartan-motherboard-memory = { $count ->
    [0] There are no RAM modules inserted.
    [one] There is 1 RAM module inserted. The inserted module can store up to {$capacity} of memory.
   *[other] There are {$count} RAM modules inserted. The inserted modules can store up to {$capacity} of memory.
    }
spartan-motherboard-ready = [color=#2dd4bf]This motherboard should be ready for use.[/color]
