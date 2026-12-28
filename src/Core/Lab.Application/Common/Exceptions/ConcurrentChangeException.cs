namespace Lab.Application.Common.Exceptions
{
    // Record kholne aur save karne ke beech kisi aur ne badal diya
    public class ConcurrentChangeException(Exception inner) : Exception("The record was changed by someone else.", inner);
}
