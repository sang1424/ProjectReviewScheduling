using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ProjectReviewScheduling.Application.Common.Interfaces
{
    
        public interface IEmailService
        {
            Task SendAsync(string to, string subject, string body);
        }

        public interface IMessagePublisher
        {
            Task PublishAsync<T>(string channel, T message);
        }
}

