--- a/Api/ConsumerWrapper.cs
+++ b/Api/ConsumerWrapper.cs
@@ -1,19 +1,41 @@
 namespace Api
 {
-    using Confluent.Kafka;
+    using Azure.Messaging.ServiceBus;
     using System;
     using System.Threading;
+    using System.Threading.Tasks;
+
     public class ConsumerWrapper
     {
         private string _topicName;
-        private ConsumerConfig _consumerConfig;
-        private Consumer<string,string> _consumer;
+        private ServiceBusClient _serviceBusClient;
+        private ServiceBusProcessor _processor;
         private static readonly Random rand = new Random();
-        public ConsumerWrapper(ConsumerConfig config,string topicName)
+
+        public ConsumerWrapper(string connectionString, string topicName)
         {
             this._topicName = topicName;
-            this._consumerConfig = config;
-            this._consumer = new Consumer<string,string>(this._consumerConfig);
-            this._consumer.Subscribe(topicName);
+            this._serviceBusClient = new ServiceBusClient(connectionString);
+            this._processor = _serviceBusClient.CreateProcessor(topicName);
+
+            // Configure message handling
+            _processor.ProcessMessageAsync += MessageHandler;
+            _processor.ProcessErrorAsync += ErrorHandler;
+        }
+
+        private async Task MessageHandler(ProcessMessageEventArgs args)
+        {
+            string body = args.Message.Body.ToString();
+            // Process message here
+            await args.CompleteMessageAsync(args.Message);
+        }
+
+        private Task ErrorHandler(ProcessErrorEventArgs args)
+        {
+            Console.WriteLine($"Error: {args.Exception.Message}");
+            return Task.CompletedTask;
         }
-        public string readMessage(){
-            var consumeResult = this._consumer.Consume();
-            return consumeResult.Value;
+
+        public async Task StartConsumingAsync()
+        {
+            await _processor.StartProcessingAsync();
         }
     }
}