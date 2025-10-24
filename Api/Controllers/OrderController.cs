--- a/Api/Controllers/OrderController.cs
+++ b/Api/Controllers/OrderController.cs
@@ -1,12 +1,12 @@
 ﻿using System;
 using System.Collections.Generic;
 using System.Linq;
 using System.Threading.Tasks;
 using Api.Models;
-using Confluent.Kafka;
+using Azure.Messaging.ServiceBus;
 using Microsoft.AspNetCore.Mvc;
 using Newtonsoft.Json;
 
 namespace Api.Controllers
 {
     [Route("api/[controller]")]
@@ -14,25 +14,35 @@ namespace Api.Controllers
     {
-        private readonly ProducerConfig config;
-        public OrderController(ProducerConfig config)
+        private readonly ServiceBusClient _serviceBusClient;
+        private readonly string _queueName = "orderrequests";
+
+        public OrderController(ServiceBusClient serviceBusClient)
         {
-            this.config = config;
+            _serviceBusClient = serviceBusClient;
         }
 
         // POST api/values
         [HttpPost]
         public async Task<ActionResult> PostAsync([FromBody]OrderRequest value)
         {
             if (!ModelState.IsValid)
             {
                 return BadRequest(ModelState);
             }
 
             //Serialize 
             string serializedOrder = JsonConvert.SerializeObject(value);
 
             Console.WriteLine("========");
             Console.WriteLine("Info: OrderController => Post => Recieved a new purchase order:");
             Console.WriteLine(serializedOrder);
             Console.WriteLine("=========");
 
-            var producer = new ProducerWrapper(this.config,"orderrequests");
-            await producer.writeMessage(serializedOrder);
+            await using ServiceBusSender sender = _serviceBusClient.CreateSender(_queueName);
+            
+            try 
+            {
+                ServiceBusMessage message = new ServiceBusMessage(serializedOrder);
+                await sender.SendMessageAsync(message);
+            }
+            catch (Exception ex)
+            {
+                // Log or handle service bus sending error
+                return StatusCode(500, "Failed to send order to queue");
+            }
 
             return Created("TransactionId", "Your order is in progress");
         }
     }
 }