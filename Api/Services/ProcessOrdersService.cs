--- a/Api/Services/ProcessOrdersService.cs
+++ b/Api/Services/ProcessOrdersService.cs
@@ -1,10 +1,10 @@
 namespace Api.Services
 {
-    using Microsoft.Extensions.Hosting;
+    using Azure.Messaging.ServiceBus;
     using System.Threading;
     using System.Threading.Tasks;
     using System;
+    using Microsoft.Extensions.Hosting;
     using Api.Models;
     using Newtonsoft.Json;
-    using Confluent.Kafka;
 
     public class ProcessOrdersService : BackgroundService
     {
-        private readonly ConsumerConfig consumerConfig;
-        private readonly ProducerConfig producerConfig;
-        public ProcessOrdersService(ConsumerConfig consumerConfig, ProducerConfig producerConfig)
+        private readonly ServiceBusClient serviceBusClient;
+        private readonly string inputQueueName;
+        private readonly string outputQueueName;
+
+        public ProcessOrdersService(ServiceBusClient serviceBusClient, string inputQueueName, string outputQueueName)
         {
-            this.producerConfig = producerConfig;
-            this.consumerConfig = consumerConfig;
+            this.serviceBusClient = serviceBusClient;
+            this.inputQueueName = inputQueueName;
+            this.outputQueueName = outputQueueName;
         }
+
         protected override async Task ExecuteAsync(CancellationToken stoppingToken)
         {
             Console.WriteLine("OrderProcessing Service Started");
-            
-            while (!stoppingToken.IsCancellationRequested)
+
+            var processor = serviceBusClient.CreateProcessor(inputQueueName);
+            processor.ProcessMessageAsync += MessageHandler;
+            processor.ProcessErrorAsync += ErrorHandler;
+
+            await processor.StartProcessingAsync(stoppingToken);
+
+            try
             {
-                var consumerHelper = new ConsumerWrapper(consumerConfig, "orderrequests");
-                string orderRequest = consumerHelper.readMessage();
+                while (!stoppingToken.IsCancellationRequested)
+                {
+                    await Task.Delay(1000, stoppingToken);
+                }
+            }
+            finally
+            {
+                await processor.StopProcessingAsync(stoppingToken);
+            }
+        }
 
-                //Deserilaize 
-                OrderRequest order = JsonConvert.DeserializeObject<OrderRequest>(orderRequest);
+        private async Task MessageHandler(ProcessMessageEventArgs args)
+        {
+            string orderRequest = args.Message.Body.ToString();
 
-                //TODO:: Process Order
-                Console.WriteLine($"Info: OrderHandler => Processing the order for {order.productname}");
-                order.status = OrderStatus.COMPLETED;
+            //Deserialize 
+            OrderRequest order = JsonConvert.DeserializeObject<OrderRequest>(orderRequest);
 
-                //Write to ReadyToShip Queue
+            //TODO:: Process Order
+            Console.WriteLine($"Info: OrderHandler => Processing the order for {order.productname}");
+            order.status = OrderStatus.COMPLETED;
 
-                var producerWrapper = new ProducerWrapper(producerConfig,"readytoship");
-                await producerWrapper.writeMessage(JsonConvert.SerializeObject(order));
-            }
+            //Write to ReadyToShip Queue
+            var sender = serviceBusClient.CreateSender(outputQueueName);
+            var message = new ServiceBusMessage(JsonConvert.SerializeObject(order));
+            await sender.SendMessageAsync(message);
+
+            await args.CompleteMessageAsync(args.Message);
+        }
+
+        private Task ErrorHandler(ProcessErrorEventArgs args)
+        {
+            Console.WriteLine($"Error processing message: {args.Exception}");
+            return Task.CompletedTask;
         }
     }
 }