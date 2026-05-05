using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using WindbellTank.Models;

namespace WindbellTank.Services
{
    /// <summary>
    /// Verilənlər bazasından cihazla məlumat sinxronizasiyasını idarə edir.
    /// "Startup Push" və "Write-Through" (anında yeniləmə) funksiyalarını təmin edir.
    /// </summary>
    public class DeviceSyncService
    {
        private readonly WindbellApiClient _apiClient;
        private readonly IServiceScopeFactory _scopeFactory;

        public DeviceSyncService(WindbellApiClient apiClient, IServiceScopeFactory scopeFactory)
        {
            _apiClient = apiClient;
            _scopeFactory = scopeFactory;
        }

        /// <summary>
        /// Proqram başladıqda bütün ayarları cihaza göndərir (Startup Push).
        /// </summary>
        public async Task SyncAllSettingsToDeviceAsync()
        {
            BackgroundLogger.Log("[SYNC] Sinxronizasiya başladı: Bütün ayarlar cihaza göndərilir...", ConsoleColor.Cyan);
            
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var store = scope.ServiceProvider.GetRequiredService<DeviceSettingsStore>();

                // Tanks
                foreach (var tank in store.Tanks)
                {
                    await SyncTankAsync(tank);
                }

                // Probes
                foreach (var probe in store.Probes)
                {
                    await SyncProbeAsync(probe);
                }

                // Sensors
                foreach (var sensor in store.Sensors)
                {
                    await SyncSensorAsync(sensor);
                }

                // Oil Products
                foreach (var oil in store.OilProducts)
                {
                    await SyncOilProductAsync(oil);
                }

                // Densities
                foreach (var density in store.Densities)
                {
                    await SyncDensityAsync(density);
                }

                // Gas Sensors
                foreach (var gas in store.GasSensors)
                {
                    await SyncGasSensorAsync(gas);
                }

                // Tank Tables
                var tankNos = store.TankTable.Select(t => t.TankNo).Distinct().ToList();
                foreach (var tankNo in tankNos)
                {
                    var entries = store.TankTable.Where(t => t.TankNo == tankNo).ToList();
                    await SyncTankTableAsync(tankNo, entries);
                }

                BackgroundLogger.Log("[SYNC] Bütün ayarların cihaza sinxronizasiyası tamamlandı.", ConsoleColor.Green);
            }
            catch (Exception ex)
            {
                BackgroundLogger.Log($"[SYNC ⚠] Startup sinxronizasiya xətası: {ex.Message}", ConsoleColor.Red);
            }
        }

        public async Task SyncTankAsync(TankSetting tank)
        {
            try
            {
                var payload = new
                {
                    tankNo = tank.TankNo,
                    oilCode = tank.OilCode,
                    diameter = tank.DiameterMm,
                    volume = tank.VolumeLiters,
                    used = tank.Enabled ? "1" : "0",
                    tankVer = tank.Version
                };
                await _apiClient.UploadTankDataAsync(payload);
                BackgroundLogger.Log($"[SYNC] Tank {tank.TankNo} cihaza göndərildi.", ConsoleColor.DarkGreen);
            }
            catch (Exception ex)
            {
                BackgroundLogger.Log($"[SYNC ⚠] Tank {tank.TankNo} xətası: {ex.Message}", ConsoleColor.DarkRed);
            }
        }

        public async Task SyncProbeAsync(ProbeSetting probe)
        {
            try
            {
                var payload = new
                {
                    tankNo = probe.TankNo,
                    probeId = probe.ProbeId,
                    type = probe.IsDensityProbe ? 1 : 0,
                    oilOffset = probe.OilOffsetMm,
                    waterOffset = probe.WaterOffsetMm,
                    oilBlind = probe.OilBlindMm,
                    highAlarm = probe.HighAlarmMm,
                    lowAlarm = probe.LowAlarmMm,
                    waterAlarm = probe.WaterAlarmMm,
                    highTemp = probe.HighTempC,
                    lowTemp = probe.LowTempC,
                    probeVer = probe.Version
                };
                await _apiClient.UploadProbeDataAsync(payload);
                BackgroundLogger.Log($"[SYNC] Prob {probe.ProbeId} cihaza göndərildi.", ConsoleColor.DarkGreen);
            }
            catch (Exception ex)
            {
                BackgroundLogger.Log($"[SYNC ⚠] Prob {probe.ProbeId} xətası: {ex.Message}", ConsoleColor.DarkRed);
            }
        }

        public async Task SyncSensorAsync(SensorSetting sensor)
        {
            try
            {
                var payload = new
                {
                    sensorNo = sensor.SensorNo,
                    sensorType = sensor.SensorType,
                    position = sensor.Position,
                    positionNum = sensor.PositionNum,
                    used = sensor.Enabled ? "1" : "0"
                };
                await _apiClient.UploadSensorSetDataAsync(payload);
                BackgroundLogger.Log($"[SYNC] Sensor {sensor.SensorNo} cihaza göndərildi.", ConsoleColor.DarkGreen);
            }
            catch (Exception ex)
            {
                BackgroundLogger.Log($"[SYNC ⚠] Sensor {sensor.SensorNo} xətası: {ex.Message}", ConsoleColor.DarkRed);
            }
        }

        public async Task SyncOilProductAsync(OilProductSetting oil)
        {
            try
            {
                var payload = new
                {
                    oilCode = oil.OilCode,
                    oilName = oil.OilName,
                    color = oil.OilColor,
                    expansionRate = oil.ExpansionRate,
                    density = oil.WeightDensity
                };
                await _apiClient.UploadOilProductDataAsync(payload);
                BackgroundLogger.Log($"[SYNC] Yağ məhsulu {oil.OilCode} cihaza göndərildi.", ConsoleColor.DarkGreen);
            }
            catch (Exception ex)
            {
                BackgroundLogger.Log($"[SYNC ⚠] Yağ məhsulu {oil.OilCode} xətası: {ex.Message}", ConsoleColor.DarkRed);
            }
        }

        public async Task SyncDensityAsync(DensitySetting density)
        {
            try
            {
                var payload = new
                {
                    tankNo = density.TankNo,
                    initDensity = density.InitDensity,
                    secondDensity = density.SecondDensity,
                    fixRate = density.FixRate,
                    densityVer = density.Version
                };
                await _apiClient.UploadDensityDataAsync(payload);
                BackgroundLogger.Log($"[SYNC] Sıxlıq {density.TankNo} cihaza göndərildi.", ConsoleColor.DarkGreen);
            }
            catch (Exception ex)
            {
                BackgroundLogger.Log($"[SYNC ⚠] Sıxlıq {density.TankNo} xətası: {ex.Message}", ConsoleColor.DarkRed);
            }
        }

        public async Task SyncGasSensorAsync(GasSensorSetting gas)
        {
            try
            {
                var payload = new
                {
                    sensorNo = gas.SensorNo,
                    position = gas.Position,
                    positionNum = gas.PositionNum,
                    used = gas.Enabled ? "1" : "0"
                };
                await _apiClient.UploadGasSensorDataAsync(payload);
                BackgroundLogger.Log($"[SYNC] Qaz sensoru {gas.SensorNo} cihaza göndərildi.", ConsoleColor.DarkGreen);
            }
            catch (Exception ex)
            {
                BackgroundLogger.Log($"[SYNC ⚠] Qaz sensoru {gas.SensorNo} xətası: {ex.Message}", ConsoleColor.DarkRed);
            }
        }

        public async Task SyncTankTableAsync(string tankNo, System.Collections.Generic.List<TankTableEntry> entries)
        {
            try
            {
                var tableData = entries.Select(e => new { height = e.HeightMm, volume = e.VolumeLiters }).ToList();
                var payload = new
                {
                    tankNo = tankNo,
                    count = tableData.Count,
                    points = tableData
                };
                await _apiClient.UploadTankVolDataAsync(payload);
                BackgroundLogger.Log($"[SYNC] Tank {tankNo} cədvəli ({tableData.Count} giriş) cihaza göndərildi.", ConsoleColor.DarkGreen);
            }
            catch (Exception ex)
            {
                BackgroundLogger.Log($"[SYNC ⚠] Tank {tankNo} cədvəl xətası: {ex.Message}", ConsoleColor.DarkRed);
            }
        }
    }
}
