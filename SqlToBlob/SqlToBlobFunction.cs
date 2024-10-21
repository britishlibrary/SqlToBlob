using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System.Data.SqlClient;
using Azure.Storage.Blobs;

namespace SqlToBlob
{
    public static class SqlToBlobFunction
    {
        [FunctionName("SqlToBlob")]
        public static async Task<IActionResult> Run(
            [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)] HttpRequest req,
            ILogger log)
        {
            string sqlConnectionString = Environment.GetEnvironmentVariable("SqlConnectionString");
            string blobConnectionString = Environment.GetEnvironmentVariable("BlobConnectionString");
            string containerName = Environment.GetEnvironmentVariable("AzureContainerName");
            string uploadcontainerpath = "";

            using (SqlConnection connection = new SqlConnection(sqlConnectionString))
            {
                await connection.OpenAsync();
                SqlCommand command = new SqlCommand("SELECT TOP 10 ShelfMark,ISSN,title FROM Master_List", connection);
                SqlDataReader reader = await command.ExecuteReaderAsync();

                StringBuilder sb = new StringBuilder();
                while (await reader.ReadAsync())
                {
                    // Assuming you have columns named "Shelfmark" and "Title"
                    sb.AppendLine($"{reader["Shelfmark"]}, {reader["ISSN"]},{reader["Title"]}");
                }

                string blobContent = sb.ToString();
                string blobName = $"data-{DateTime.UtcNow:yyyyMMddHHmmss}.txt";
                uploadcontainerpath = Environment.GetEnvironmentVariable("AzureContainerPath")+blobName;

                BlobServiceClient blobServiceClient = new BlobServiceClient(blobConnectionString);
                BlobContainerClient containerClient = blobServiceClient.GetBlobContainerClient(containerName);
               // await containerClient.CreateIfNotExistsAsync();
                BlobClient blobClient = containerClient.GetBlobClient(blobName);
                using (MemoryStream stream = new MemoryStream(Encoding.UTF8.GetBytes(blobContent)))
                {
                    await blobClient.UploadAsync(stream, true);
                }
            }
            string linkText = " Here";

            string responseMessage = $"<br><html><body><h3>Data exported to Blob Storage. To download click<a href=\"{uploadcontainerpath}\">{linkText}</a></h3></body></html>";

            return new ContentResult
            {
                Content = responseMessage,
                ContentType = "text/html",
                StatusCode = 200,
            };
        }
    }
}
