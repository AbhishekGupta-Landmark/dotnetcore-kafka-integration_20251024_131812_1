using System;
 using System.Collections.Generic;
 using System.Linq;
 using System.Threading.Tasks;
+using Azure.Messaging.ServiceBus;
 using Microsoft.AspNetCore.Builder;
 using Microsoft.AspNetCore.Hosting;
 using Microsoft.AspNetCore.HttpsPolicy;
 using Microsoft.AspNetCore.Mvc;
 using Microsoft.Extensions.Configuration;
 using Microsoft.Extensions.DependencyInjection;
 using Microsoft.Extensions.Logging;
 using Microsoft.Extensions.Options;
 using HostedServices = Microsoft.Extensions.Hosting;
 using Api.Services;
-using Confluent.Kafka;

 namespace Api
 {
     public class Startup
     {
         public Startup(IConfiguration configuration)
         {
             Configuration = configuration;
         }
 
         public IConfiguration Configuration { get; }
 
         // This method gets called by the runtime. Use this method to add services to the container.
         public void ConfigureServices(IServiceCollection services)
         {
             services.AddMvc().SetCompatibilityVersion(CompatibilityVersion.Version_2_1);
             services.AddSingleton<HostedServices.IHostedService, ProcessOrdersService>();
             
-            var producerConfig = new ProducerConfig();
-            var consumerConfig = new ConsumerConfig();
-            Configuration.Bind("producer",producerConfig);
-            Configuration.Bind("consumer",consumerConfig);
+            var serviceBusConnectionString = Configuration["ServiceBus:ConnectionString"];
+            var topicName = Configuration["ServiceBus:TopicName"];
+            var subscriptionName = Configuration["ServiceBus:SubscriptionName"];
 
-            services.AddSingleton<ProducerConfig>(producerConfig);
-            services.AddSingleton<ConsumerConfig>(consumerConfig);
+            services.AddSingleton(new ServiceBusClient(serviceBusConnectionString));
+            services.AddSingleton(sp => 
+                sp.GetRequiredService<ServiceBusClient>().CreateSender(topicName));
+            services.AddSingleton(sp => 
+                sp.GetRequiredService<ServiceBusClient>().CreateReceiver(topicName, subscriptionName));
         }
 
         // This method gets called by the runtime. Use this method to configure the HTTP request pipeline.
         public void Configure(IApplicationBuilder app, IHostingEnvironment env)
         {
             if (env.IsDevelopment())
             {
                 app.UseDeveloperExceptionPage();
             }
             else
             {
                 app.UseHsts();
             }
 
             //app.UseHttpsRedirection();
             app.UseMvc();
         }
     }
 }