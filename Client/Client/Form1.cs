using System;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

namespace Client
{
    public partial class Form1 : Form
    {
        TcpClient client;
        NetworkStream stream;

        public Form1()
        {
            InitializeComponent();
        }

        private void btnBrowse_Click(object sender, EventArgs e)
        {
            openFileDialog1.Title = "Select File";

            if (openFileDialog1.ShowDialog() == DialogResult.OK)
            {
                txtFilePath.Text = openFileDialog1.FileName;
            }
        }

        private async void btnSend_Click(object sender, EventArgs e)
        {
            try
            {
                if (!File.Exists(txtFilePath.Text))
                {
                    MessageBox.Show("Please select a file.");
                    return;
                }

                btnSend.Enabled = false;

                AddLog("Connecting to server...");

                client = new TcpClient();

                await client.ConnectAsync("127.0.0.1", 5000);

                stream = client.GetStream();

                AddLog("Connected.");


                string path = txtFilePath.Text;

                byte[] fileBytes =
                    File.ReadAllBytes(path);

                string fileName =
                    Path.GetFileName(path);

                int fileSize = fileBytes.Length;

                AddLog("Reading file...");
                AddLog("File Size: " + fileSize + " bytes");


                byte[] sizeBytes =
                    BitConverter.GetBytes(fileSize);

                await stream.WriteAsync(
                    sizeBytes,
                    0,
                    sizeBytes.Length
                );


                byte[] fileNameBytes =
                    Encoding.UTF8.GetBytes(fileName);

                byte[] fileNameLength =
                    BitConverter.GetBytes(fileNameBytes.Length);

                await stream.WriteAsync(
                    fileNameLength,
                    0,
                    fileNameLength.Length
                );


                await stream.WriteAsync(
                    fileNameBytes,
                    0,
                    fileNameBytes.Length
                );


                progressBar1.Value = 0;

                int chunkSize = 4096;
                int sent = 0;

                while (sent < fileBytes.Length)
                {
                    int remaining =
                        fileBytes.Length - sent;

                    int sendSize =
                        remaining > chunkSize
                        ? chunkSize
                        : remaining;

                    await stream.WriteAsync(
                        fileBytes,
                        sent,
                        sendSize
                    );

                    sent += sendSize;

                    int progress =
                        (int)((sent * 100.0) / fileBytes.Length);

                    progressBar1.Value = progress;
                }

                AddLog("File Sent Successfully.");


                byte[] zipSizeBuffer = new byte[4];

                await stream.ReadAsync(
                    zipSizeBuffer,
                    0,
                    4
                );

                int zipSize =
                    BitConverter.ToInt32(zipSizeBuffer, 0);

                AddLog("Receiving ZIP...");
                AddLog("ZIP Size: " + zipSize + " bytes");


                byte[] zipNameLengthBuffer =
                    new byte[4];

                await stream.ReadAsync(
                    zipNameLengthBuffer,
                    0,
                    4
                );

                int zipNameLength =
                    BitConverter.ToInt32(
                        zipNameLengthBuffer,
                        0
                    );


                byte[] zipNameBuffer =
                    new byte[zipNameLength];

                await stream.ReadAsync(
                    zipNameBuffer,
                    0,
                    zipNameBuffer.Length
                );

                string zipFileName =
                    Encoding.UTF8.GetString(zipNameBuffer);


                byte[] zipData =
                    new byte[zipSize];

                int totalRead = 0;

                progressBar1.Value = 0;

                while (totalRead < zipSize)
                {
                    int read =
                        await stream.ReadAsync(
                            zipData,
                            totalRead,
                            zipSize - totalRead
                        );

                    if (read <= 0)
                        break;

                    totalRead += read;

                    int progress =
                        (int)((totalRead * 100.0) / zipSize);

                    progressBar1.Value = progress;
                }

                saveFileDialog1.FileName =
                    zipFileName;

                saveFileDialog1.Filter =
                    "ZIP File|*.zip";

                if (saveFileDialog1.ShowDialog()
                    == DialogResult.OK)
                {
                    File.WriteAllBytes(
                        saveFileDialog1.FileName,
                        zipData
                    );

                    AddLog("ZIP Saved:");
                    AddLog(saveFileDialog1.FileName);

                    MessageBox.Show(
                        "Compressed file received successfully."
                    );
                }

                stream.Close();
                client.Close();

                AddLog("Connection Closed.");
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
            finally
            {
                btnSend.Enabled = true;
            }
        }

        void AddLog(string message)
        {
            richTextBox1.AppendText(
                "[" + DateTime.Now.ToLongTimeString() + "] "
                + message
                + Environment.NewLine
            );
        }
    }
}