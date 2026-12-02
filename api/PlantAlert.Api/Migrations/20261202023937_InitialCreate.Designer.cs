using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using PlantAlert.Api.Data;

#nullable disable

namespace PlantAlert.Api.Migrations
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20261202023937_InitialCreate")]
    partial class InitialCreate
    {
        protected override void BuildTargetModel(ModelBuilder modelBuilder)
        {
#pragma warning disable 612, 618
            modelBuilder
                .HasAnnotation("ProductVersion", "10.0.15")
                .HasAnnotation("Relational:MaxIdentifierLength", 128);

            SqlServerModelBuilderExtensions.UseIdentityColumns(modelBuilder);

            modelBuilder.Entity("PlantAlert.Api.Data.Alert", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));

                    b.Property<DateTimeOffset?>("AcknowledgedAt")
                        .HasColumnType("datetimeoffset");

                    b.Property<string>("AcknowledgedBy")
                        .HasMaxLength(200)
                        .HasColumnType("nvarchar(200)");

                    b.Property<DateTimeOffset>("CreatedAt")
                        .HasColumnType("datetimeoffset");

                    b.Property<double>("Limit")
                        .HasColumnType("float");

                    b.Property<int>("MachineId")
                        .HasColumnType("int");

                    b.Property<string>("Metric")
                        .IsRequired()
                        .HasMaxLength(20)
                        .HasColumnType("nvarchar(20)");

                    b.Property<string>("Severity")
                        .IsRequired()
                        .HasMaxLength(20)
                        .HasColumnType("nvarchar(20)");

                    b.Property<string>("Status")
                        .IsRequired()
                        .HasMaxLength(20)
                        .HasColumnType("nvarchar(20)");

                    b.Property<double>("Value")
                        .HasColumnType("float");

                    b.HasKey("Id");

                    b.HasIndex("MachineId", "Metric", "Status");

                    b.ToTable("Alerts");
                });

            modelBuilder.Entity("PlantAlert.Api.Data.Machine", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));

                    b.Property<double>("MaxPressure")
                        .HasColumnType("float");

                    b.Property<double>("MaxSpeed")
                        .HasColumnType("float");

                    b.Property<double>("MaxTemperature")
                        .HasColumnType("float");

                    b.Property<double>("MinPressure")
                        .HasColumnType("float");

                    b.Property<double>("MinSpeed")
                        .HasColumnType("float");

                    b.Property<double>("MinTemperature")
                        .HasColumnType("float");

                    b.Property<string>("Name")
                        .IsRequired()
                        .HasMaxLength(200)
                        .HasColumnType("nvarchar(200)");

                    b.Property<string>("Type")
                        .IsRequired()
                        .HasMaxLength(200)
                        .HasColumnType("nvarchar(200)");

                    b.HasKey("Id");

                    b.HasIndex("Name")
                        .IsUnique();

                    b.ToTable("Machines");

                    b.HasData(
                        new
                        {
                            Id = 1,
                            MaxPressure = 8.0,
                            MaxSpeed = 60.0,
                            MaxTemperature = 35.0,
                            MinPressure = 2.0,
                            MinSpeed = 20.0,
                            MinTemperature = 18.0,
                            Name = "TP-01",
                            Type = "Tablet Press"
                        },
                        new
                        {
                            Id = 2,
                            MaxPressure = 4.0,
                            MaxSpeed = 400.0,
                            MaxTemperature = 45.0,
                            MinPressure = 1.0,
                            MinSpeed = 100.0,
                            MinTemperature = 20.0,
                            Name = "GR-01",
                            Type = "Granulator"
                        },
                        new
                        {
                            Id = 3,
                            MaxPressure = 3.0,
                            MaxSpeed = 20.0,
                            MaxTemperature = 60.0,
                            MinPressure = 1.0,
                            MinSpeed = 5.0,
                            MinTemperature = 35.0,
                            Name = "CP-01",
                            Type = "Coating Pan"
                        },
                        new
                        {
                            Id = 4,
                            MaxPressure = 2.5,
                            MaxSpeed = 1500.0,
                            MaxTemperature = 80.0,
                            MinPressure = 1.0,
                            MinSpeed = 900.0,
                            MinTemperature = 40.0,
                            Name = "FBD-01",
                            Type = "Fluid Bed Dryer"
                        },
                        new
                        {
                            Id = 5,
                            MaxPressure = 7.0,
                            MaxSpeed = 120.0,
                            MaxTemperature = 160.0,
                            MinPressure = 4.0,
                            MinSpeed = 30.0,
                            MinTemperature = 120.0,
                            Name = "BP-01",
                            Type = "Blister Packer"
                        });
                });

            modelBuilder.Entity("PlantAlert.Api.Data.MaintenanceRecord", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));

                    b.Property<string>("Description")
                        .IsRequired()
                        .HasMaxLength(200)
                        .HasColumnType("nvarchar(200)");

                    b.Property<int>("MachineId")
                        .HasColumnType("int");

                    b.Property<DateTimeOffset>("PerformedAt")
                        .HasColumnType("datetimeoffset");

                    b.Property<string>("PerformedBy")
                        .IsRequired()
                        .HasMaxLength(200)
                        .HasColumnType("nvarchar(200)");

                    b.HasKey("Id");

                    b.HasIndex("MachineId");

                    b.ToTable("MaintenanceRecords");
                });

            modelBuilder.Entity("PlantAlert.Api.Data.Telemetry", b =>
                {
                    b.Property<long>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("bigint");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<long>("Id"));

                    b.Property<int>("MachineId")
                        .HasColumnType("int");

                    b.Property<double>("Pressure")
                        .HasColumnType("float");

                    b.Property<double>("Speed")
                        .HasColumnType("float");

                    b.Property<string>("Status")
                        .IsRequired()
                        .HasMaxLength(20)
                        .HasColumnType("nvarchar(20)");

                    b.Property<double>("Temperature")
                        .HasColumnType("float");

                    b.Property<DateTimeOffset>("Timestamp")
                        .HasColumnType("datetimeoffset");

                    b.HasKey("Id");

                    b.HasIndex("MachineId", "Timestamp");

                    b.ToTable("Telemetry");
                });

            modelBuilder.Entity("PlantAlert.Api.Data.Alert", b =>
                {
                    b.HasOne("PlantAlert.Api.Data.Machine", "Machine")
                        .WithMany()
                        .HasForeignKey("MachineId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("Machine");
                });

            modelBuilder.Entity("PlantAlert.Api.Data.MaintenanceRecord", b =>
                {
                    b.HasOne("PlantAlert.Api.Data.Machine", "Machine")
                        .WithMany()
                        .HasForeignKey("MachineId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("Machine");
                });

            modelBuilder.Entity("PlantAlert.Api.Data.Telemetry", b =>
                {
                    b.HasOne("PlantAlert.Api.Data.Machine", null)
                        .WithMany()
                        .HasForeignKey("MachineId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();
                });
#pragma warning restore 612, 618
        }
    }
}
