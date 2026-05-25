using System;
using System.IO;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace StudentConsultationLogs
{
    class Program
    {
        static string recordFile = "consultations.txt";
        static string auditFile = "audit_log.txt";

        static void Main(string[] args)
        {
            InitializeStorage();

            while (true)
            {
                Console.Clear();

                Console.WriteLine("======================================");
                Console.WriteLine(" STUDENT CONSULTATION LOG SYSTEM");
                Console.WriteLine("======================================");
                Console.WriteLine("[1] Add Consultation");
                Console.WriteLine("[2] View Records");
                Console.WriteLine("[3] Search Record");
                Console.WriteLine("[4] Update Record");
                Console.WriteLine("[5] Soft Delete Record");
                Console.WriteLine("[6] Hard Delete Record");
                Console.WriteLine("[7] Generate Report");
                Console.WriteLine("[8] Exit");
                Console.WriteLine("======================================");
                Console.Write("Enter Choice: ");

                string choice = Console.ReadLine();

                try
                {
                    switch (choice)
                    {
                        case "1":
                            AddRecord();
                            break;
                        case "2":
                            ViewRecords();
                            break;
                        case "3":
                            SearchRecord();
                            break;
                        case "4":
                            UpdateRecord();
                            break;
                        case "5":
                            SoftDeleteRecord();
                            break;
                        case "6":
                            HardDeleteRecord();
                            break;
                        case "7":
                            GenerateReport();
                            break;
                        case "8":
                            Console.WriteLine("Exiting program...");
                            return;
                        default:
                            Console.WriteLine("Invalid choice.");
                            break;
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine("ERROR: " + ex.Message);
                    LogAudit("ERROR", ex.Message);
                }

                Console.WriteLine("\nPress any key to continue...");
                Console.ReadKey();
            }
        }

        static void InitializeStorage()
        {
            try
            {
                if (!File.Exists(recordFile))
                    File.Create(recordFile).Close();

                if (!File.Exists(auditFile))
                    File.Create(auditFile).Close();

                LogAudit("SYSTEM", "Storage initialized");
            }
            catch (Exception ex)
            {
                Console.WriteLine("Initialization Error: " + ex.Message);
            }
        }

        static void AddRecord()
        {
            Console.Clear();
            Console.WriteLine("===== ADD CONSULTATION =====");

            Console.Write("Student Name: ");
            string studentName = Console.ReadLine();

            Console.Write("Student ID: ");
            string studentId = Console.ReadLine();

            Console.Write("Course: ");
            string course = Console.ReadLine();

            Console.Write("Consultation Topic: ");
            string topic = Console.ReadLine();

            if (string.IsNullOrWhiteSpace(studentName) ||
                string.IsNullOrWhiteSpace(studentId) ||
                string.IsNullOrWhiteSpace(course) ||
                string.IsNullOrWhiteSpace(topic))
            {
                Console.WriteLine("All fields are required.");
                LogAudit("ERROR", "Validation failed during add.");
                return;
            }

            string recordId = Guid.NewGuid().ToString("N").Substring(0, 8);
            string createdAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            string updatedAt = createdAt;
            bool isActive = true;

            string rawData = string.Join("|",
                recordId,
                studentName,
                studentId,
                course,
                topic,
                createdAt,
                updatedAt,
                isActive.ToString());

            string checksum = GenerateChecksum(rawData);
            string finalRecord = rawData + "|" + checksum;

            File.AppendAllText(recordFile, finalRecord + Environment.NewLine);

            Console.WriteLine("Record added successfully.");
            LogAudit("ADD", "Added Record ID: " + recordId);
        }

        static void ViewRecords()
        {
            Console.Clear();
            Console.WriteLine("===== ACTIVE RECORDS =====");

            string[] records = File.ReadAllLines(recordFile);

            if (records.Length == 0)
            {
                Console.WriteLine("No records found.");
                return;
            }

            foreach (string record in records)
            {
                if (string.IsNullOrWhiteSpace(record))
                    continue;

                string[] parts = record.Split('|');
                if (parts.Length < 9)
                    continue;

                bool isActive = parts[7].Equals("True", StringComparison.OrdinalIgnoreCase);

                if (isActive)
                    DisplayRecord(parts);
            }

            LogAudit("READ", "Viewed all records");
        }

        static void SearchRecord()
        {
            Console.Clear();

            Console.Write("Enter Student Name: ");
            string keyword = (Console.ReadLine() ?? "").Trim().ToLower();

            string[] records = File.ReadAllLines(recordFile);
            bool found = false;

            foreach (string record in records)
            {
                if (string.IsNullOrWhiteSpace(record))
                    continue;

                string[] parts = record.Split('|');
                if (parts.Length < 9)
                    continue;

                if (parts[1].ToLower().Contains(keyword))
                {
                    DisplayRecord(parts);
                    found = true;
                }
            }

            if (!found)
                Console.WriteLine("No matching records found.");

            LogAudit("SEARCH", "Searched records");
        }

        static void UpdateRecord()
        {
            Console.Clear();

            Console.Write("Enter Record ID: ");
            string id = Console.ReadLine();

            List<string> updatedRecords = new List<string>();
            string[] records = File.ReadAllLines(recordFile);
            bool found = false;

            foreach (string record in records)
            {
                if (string.IsNullOrWhiteSpace(record))
                    continue;

                string[] parts = record.Split('|');
                if (parts.Length < 9)
                    continue;

                if (parts[0] == id)
                {
                    found = true;

                    Console.Write("New Consultation Topic: ");
                    string newTopic = Console.ReadLine();

                    if (string.IsNullOrWhiteSpace(newTopic))
                    {
                        Console.WriteLine("Topic cannot be empty.");
                        return;
                    }

                    parts[4] = newTopic;
                    parts[6] = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

                    string rawData = string.Join("|",
                        parts[0], parts[1], parts[2], parts[3],
                        parts[4], parts[5], parts[6], parts[7]);

                    parts[8] = GenerateChecksum(rawData);
                    updatedRecords.Add(string.Join("|", parts));

                    LogAudit("UPDATE", "Updated Record ID: " + id);
                }
                else
                {
                    updatedRecords.Add(record);
                }
            }

            File.WriteAllLines(recordFile, updatedRecords);

            if (found)
                Console.WriteLine("Record updated successfully.");
            else
                Console.WriteLine("Record not found.");
        }

        static void SoftDeleteRecord()
        {
            Console.Clear();

            Console.Write("Enter Record ID: ");
            string id = Console.ReadLine();

            List<string> updatedRecords = new List<string>();
            string[] records = File.ReadAllLines(recordFile);
            bool found = false;

            foreach (string record in records)
            {
                if (string.IsNullOrWhiteSpace(record))
                    continue;

                string[] parts = record.Split('|');
                if (parts.Length < 9)
                    continue;

                if (parts[0] == id)
                {
                    found = true;

                    parts[7] = "False";
                    parts[6] = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

                    string rawData = string.Join("|",
                        parts[0], parts[1], parts[2], parts[3],
                        parts[4], parts[5], parts[6], parts[7]);

                    parts[8] = GenerateChecksum(rawData);
                    updatedRecords.Add(string.Join("|", parts));

                    LogAudit("DELETE", "Soft deleted Record ID: " + id);
                }
                else
                {
                    updatedRecords.Add(record);
                }
            }

            File.WriteAllLines(recordFile, updatedRecords);

            if (found)
                Console.WriteLine("Record soft deleted.");
            else
                Console.WriteLine("Record not found.");
        }

        static void HardDeleteRecord()
        {
            Console.Clear();

            Console.Write("Enter Record ID: ");
            string id = Console.ReadLine();

            List<string> updatedRecords = new List<string>();
            string[] records = File.ReadAllLines(recordFile);
            bool found = false;

            foreach (string record in records)
            {
                if (string.IsNullOrWhiteSpace(record))
                    continue;

                string[] parts = record.Split('|');
                if (parts.Length < 9)
                    continue;

                if (parts[0] != id)
                    updatedRecords.Add(record);
                else
                    found = true;
            }

            File.WriteAllLines(recordFile, updatedRecords);

            if (found)
            {
                Console.WriteLine("Record hard deleted.");
                LogAudit("DELETE", "Hard deleted Record ID: " + id);
            }
            else
            {
                Console.WriteLine("Record not found.");
            }
        }

        static void GenerateReport()
        {
            Console.Clear();

            string[] records = File.ReadAllLines(recordFile);
            int activeCount = 0;
            int inactiveCount = 0;

            foreach (string record in records)
            {
                if (string.IsNullOrWhiteSpace(record))
                    continue;

                string[] parts = record.Split('|');
                if (parts.Length < 9)
                    continue;

                bool isActive = parts[7].Equals("True", StringComparison.OrdinalIgnoreCase);

                if (isActive)
                    activeCount++;
                else
                    inactiveCount++;
            }

            Console.WriteLine("===== REPORT =====");
            Console.WriteLine("Active Records   : " + activeCount);
            Console.WriteLine("Inactive Records : " + inactiveCount);
            Console.WriteLine("Total Records    : " + (activeCount + inactiveCount));

            LogAudit("REPORT", "Generated report");
        }

        static void DisplayRecord(string[] parts)
        {
            Console.WriteLine("----------------------------------");
            Console.WriteLine("Record ID      : " + parts[0]);
            Console.WriteLine("Student Name   : " + parts[1]);
            Console.WriteLine("Student ID     : " + parts[2]);
            Console.WriteLine("Course         : " + parts[3]);
            Console.WriteLine("Topic          : " + parts[4]);
            Console.WriteLine("Created At     : " + parts[5]);
            Console.WriteLine("Updated At     : " + parts[6]);
            Console.WriteLine("Is Active      : " + parts[7]);
            Console.WriteLine("----------------------------------");
        }

        static string GenerateChecksum(string input)
        {
            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(input));
                StringBuilder builder = new StringBuilder();

                foreach (byte b in bytes)
                {
                    builder.Append(b.ToString("x2"));
                }

                return builder.ToString();
            }
        }

        static void LogAudit(string action, string details)
        {
            string log = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " | " + action + " | " + details;
            File.AppendAllText(auditFile, log + Environment.NewLine);
        }
    }
}