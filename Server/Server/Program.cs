using System;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Sockets;
using System.Threading;

namespace Server
{
    class Program
    {
        static TcpListener server;

        static void Main(string[] args)
        {
            Console.Title = "Compression Server";

            try
            {
                server = new TcpListener(IPAddress.Any, 5000);

                server.Start();

                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine("==================================");
                Console.WriteLine(" Compression Server Started ");
                Console.WriteLine(" Port: 5000 ");
                Console.WriteLine("==================================");
                Console.ResetColor();

                while (true)
                {
                    TcpClient client = server.AcceptTcpClient();

                    Console.ForegroundColor = ConsoleColor.Yellow;
                    Console.WriteLine("\nClient Connected: "
                        + client.Client.RemoteEndPoint);
                    Console.ResetColor();

                    Thread t = new Thread(() =>
                    {
                        HandleClient(client);
                    });

                    t.IsBackground = true;
                    t.Start();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Server Error: " + ex.Message);
            }
        }

        static void HandleClient(TcpClient client)
        {
            NetworkStream stream = null;

            try
            {
                stream = client.GetStream();

                byte[] sizeBuffer = new byte[4];

                int sizeRead = stream.Read(sizeBuffer, 0, 4);

                if (sizeRead <= 0)
                    return;

                int fileSize = BitConverter.ToInt32(sizeBuffer, 0);

                Console.WriteLine("Receiving File Size: "
                    + fileSize + " bytes");

                byte[] nameLengthBuffer = new byte[4];

                stream.Read(nameLengthBuffer, 0, 4);

                int fileNameLength =
                    BitConverter.ToInt32(nameLengthBuffer, 0);

                byte[] fileNameBuffer =
                    new byte[fileNameLength];

                stream.Read(
                    fileNameBuffer,
                    0,
                    fileNameBuffer.Length
                );

                string fileName =
                    System.Text.Encoding.UTF8.GetString(fileNameBuffer);

                Console.WriteLine("File Name: " + fileName);


                byte[] fileData = new byte[fileSize];

                int totalRead = 0;

                while (totalRead < fileSize)
                {
                    int read = stream.Read(
                        fileData,
                        totalRead,
                        fileSize - totalRead
                    );

                    if (read <= 0)
                        break;

                    totalRead += read;
                }

                Console.WriteLine("Received: "
                    + totalRead + " bytes");


                string receiveFolder =
                    Path.Combine(
                        Environment.CurrentDirectory,
                        "ReceivedFiles"
                    );

                if (!Directory.Exists(receiveFolder))
                {
                    Directory.CreateDirectory(receiveFolder);
                }

                string originalFilePath =
                    Path.Combine(receiveFolder, fileName);

                File.WriteAllBytes(originalFilePath, fileData);

                Console.ForegroundColor = ConsoleColor.Cyan;
                Console.WriteLine("File Saved:");
                Console.WriteLine(originalFilePath);
                Console.ResetColor();

                string zipFileName =
                    Path.GetFileNameWithoutExtension(fileName)
                    + ".zip";

                string zipPath =
                    Path.Combine(receiveFolder, zipFileName);

                if (File.Exists(zipPath))
                {
                    File.Delete(zipPath);
                }

                using (FileStream zipToOpen =
                    new FileStream(zipPath, FileMode.Create))
                {
                    using (ZipArchive archive =
                        new ZipArchive(
                            zipToOpen,
                            ZipArchiveMode.Create))
                    {
                        archive.CreateEntryFromFile(
                            originalFilePath,
                            fileName
                        );
                    }
                }

                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine("Compressed Successfully:");
                Console.WriteLine(zipPath);
                Console.ResetColor();

                byte[] zipBytes =
                    File.ReadAllBytes(zipPath);

                int zipSize = zipBytes.Length;

                Console.WriteLine("ZIP Size: "
                    + zipSize + " bytes");

                byte[] zipSizeBytes =
                    BitConverter.GetBytes(zipSize);

                stream.Write(
                    zipSizeBytes,
                    0,
                    zipSizeBytes.Length
                );


                byte[] zipNameBytes =
                    System.Text.Encoding.UTF8.GetBytes(zipFileName);

                byte[] zipNameLength =
                    BitConverter.GetBytes(zipNameBytes.Length);

                stream.Write(
                    zipNameLength,
                    0,
                    zipNameLength.Length
                );


                stream.Write(
                    zipNameBytes,
                    0,
                    zipNameBytes.Length
                );

                stream.Write(
                    zipBytes,
                    0,
                    zipBytes.Length
                );

                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine("ZIP Sent To Client");
                Console.ResetColor();
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("Client Error: " + ex.Message);
                Console.ResetColor();
            }
            finally
            {
                if (stream != null)
                    stream.Close();

                client.Close();

                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine("Client Disconnected");
                Console.ResetColor();
            }
        }
    }
}