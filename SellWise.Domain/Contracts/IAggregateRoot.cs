namespace SellWise.Domain.Contracts;

public interface IAggregateRoot<TKey> where TKey : IComparable<TKey> {
    TKey Id { get; set; }
}
