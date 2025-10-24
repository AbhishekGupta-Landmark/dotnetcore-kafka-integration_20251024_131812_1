--- a/Api/ProducerWrapper.cs
+++ b/Api/ProducerWrapper.cs
@@ -1,22 +1,23 @@
 namespace Api
 {
-    using Confluent.Kafka;
+    using Azure.Messaging.ServiceBus;
     using System;
     using System.Threading;
     using System.Threading.Tasks;
 
     public class ProducerWrapper
     {
         private string _topicName;
-        private Producer<string,string> _producer;
-        private ProducerConfig _config;
+        private ServiceBusSender _sender;
+        private ServiceBusClient _client;
         private static readonly Random rand = new Random();
 
-        public ProducerWrapper(ProducerConfig config,string topicName)
+        public ProducerWrapper(string connectionString, string topicName)
         {
             this._topicName = topicName;
-            this._config = config;
-            this._producer = new Producer<string,string>(this._config);
-            this._producer.OnError += (_,e)=>{
-                Console.WriteLine("Exception:"+e);
+            this._client = new ServiceBusClient(connectionString);
+            this._sender = _client.CreateSender(topicName);
+            
+            // Error handling would typically be done via try-catch or ServiceBusException
+            try {
+                // Initialization logic if needed
+            } catch (Exception e) {
+                Console.WriteLine("Exception: " + e);
             };
         }
-        public async Task writeMessage(string message){
-            var dr = await this._producer.ProduceAsync(this._topicName, new Message<string, string>()
-                        {
-                            Key = rand.Next(5).ToString(),
-                            Value = message
-                        });
-            Console.WriteLine($"KAFKA => Delivered '{dr.Value}' to '{dr.TopicPartitionOffset}'");
+        public async Task writeMessage(string message){
+            var serviceBusMessage = new ServiceBusMessage(message)
+            {
+                PartitionKey = rand.Next(5).ToString()
+            };
+
+            await this._sender.SendMessageAsync(serviceBusMessage);
+            Console.WriteLine($"ServiceBus => Delivered '{message}' to '{_topicName}'");
             return;
         }
     }
 }