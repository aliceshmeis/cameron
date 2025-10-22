namespace Lending.Core.Business.JournalChannel
{
    public interface IJournalQueue<t,j>
    {
        Task Produce(JournalItem<t,j> message);
        ValueTask<JournalItem<t, j>> Consume(CancellationToken cancellationToken);
    }

    public class JournalItem<t,j>
    {
        public t Values { get; set; }
        public j Operation  { get; set; }
    }
}
