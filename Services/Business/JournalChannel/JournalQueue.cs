using System.Threading.Channels;

namespace Lending.Core.Business.JournalChannel
{
    public class JournalQueue<t,j> : IJournalQueue<t,j>
    {
        private readonly Channel<JournalItem<t,j>> _channel;

        public JournalQueue()
        {

            _channel = Channel.CreateBounded<JournalItem<t, j>>(new BoundedChannelOptions(100)
            {
                FullMode = BoundedChannelFullMode.Wait,
                SingleReader = true
            });
        }
        public async Task Produce(JournalItem<t, j> message)
        {
            await _channel.Writer.WriteAsync(message);
        }
        public async ValueTask<JournalItem<t, j>> Consume(CancellationToken cancellationToken)
        {
            return await _channel.Reader.ReadAsync(cancellationToken);
        }
    }
}
