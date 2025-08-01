\
    using Grpc.Core;
    using Grpc.Net.Client;
    using Microsoft.AspNetCore.Builder;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Hosting;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net.Http;
    using System.Net.Http.Json;
    using System.Threading.Channels;
    using System.Threading.Tasks;

    record Req(string Prompt,uint Max,IServerStreamWriter<inference.Token> Stream);

    class Batcher
    {
        readonly Channel<Req> ch=Channel.CreateUnbounded<Req>();
        readonly HttpClient http;
        public Batcher(HttpClient h){http=h;_=_loop();}
        public ValueTask Enqueue(Req r)=>ch.Writer.WriteAsync(r);
        async Task _loop()
        {
            var buf=new List<Req>();
            while(await ch.Reader.WaitToReadAsync())
            {
                buf.Clear();
                while(buf.Count<32&&ch.Reader.TryRead(out var r))buf.Add(r);
                if(buf.Count==0)continue;
                var body=new{prompts=buf.Select(x=>x.Prompt).ToArray(),max_tokens=buf[0].Max};
                var res=await http.PostAsJsonAsync("/generate",body);
                var data=await res.Content.ReadFromJsonAsync<List<List<inference.Token>>>();
                for(var i=0;i<buf.Count;i++)foreach(var t in data[i])await buf[i].Stream.WriteAsync(t);
            }
        }
    }

    class Service:inference.Infer.InferBase
    {
        readonly Batcher b;
        public Service(Batcher x)=>b=x;
        public override Task Generate(inference.GenerateRequest r,IServerStreamWriter<inference.Token> s,ServerCallContext c)
            => b.Enqueue(new Req(r.Prompt,r.MaxTokens,s)).AsTask();
    }

    class Startup
    {
        public void ConfigureServices(IServiceCollection s){s.AddGrpc();s.AddHttpClient();s.AddSingleton<Batcher>();}
        public void Configure(IApplicationBuilder a){a.UseRouting();a.UseEndpoints(e=>e.MapGrpcService<Service>());}
    }

    class Program
    {
        static void Main(string[] a)
            => Host.CreateDefaultBuilder(a)
                  .ConfigureWebHostDefaults(w=>{w.UseUrls("http://0.0.0.0:5000");w.UseStartup<Startup>();})
                  .Build().Run();
    }
