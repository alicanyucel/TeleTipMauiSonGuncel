package com.companyname.teletipmaui

import android.app.Notification
import android.app.NotificationChannel
import android.app.NotificationManager
import android.app.Service
import android.content.Intent
import android.content.pm.ServiceInfo
import android.os.Build
import android.os.IBinder
import androidx.core.app.NotificationCompat
import androidx.core.content.ContextCompat
import androidx.health.services.client.ExerciseUpdateCallback
import androidx.health.services.client.HealthServices
import androidx.health.services.client.data.DataType
import androidx.health.services.client.data.ExerciseConfig
import androidx.health.services.client.data.ExerciseType
import androidx.health.services.client.data.ExerciseUpdate
import com.google.android.gms.wearable.PutDataMapRequest
import com.google.android.gms.wearable.Wearable
import java.util.concurrent.Executor

class WatchExerciseService : Service() {
	private val callbackExecutor: Executor by lazy { ContextCompat.getMainExecutor(this) }
	private val exerciseClient by lazy { HealthServices.getClient(this).exerciseClient }
	private var latestHeartRate: Long? = null

	private val exerciseCallback = object : ExerciseUpdateCallback {
		override fun onExerciseUpdateReceived(update: ExerciseUpdate) {
			val bpm = update.latestMetrics.getData(DataType.HEART_RATE_BPM).lastOrNull()?.value
			if (bpm != null && bpm.isFinite() && bpm > 0) {
				latestHeartRate = bpm.toLong()
				publishSnapshot(active = true)
			}
		}

		override fun onLapSummaryReceived(lapSummary: androidx.health.services.client.data.ExerciseLapSummary) = Unit

		override fun onAvailabilityChanged(
			dataType: DataType<*, *>,
			availability: androidx.health.services.client.data.Availability
		) = Unit

		override fun onRegistered() = Unit

		override fun onRegistrationFailed(throwable: Throwable) {
			publishSnapshot(active = false)
			stopSelf()
		}
	}

	override fun onCreate() {
		super.onCreate()
		createNotificationChannel()
		val notification = buildNotification("Saat sensörü hazırlanıyor")
		if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.UPSIDE_DOWN_CAKE) {
			startForeground(NOTIFICATION_ID, notification, ServiceInfo.FOREGROUND_SERVICE_TYPE_HEALTH)
		} else {
			startForeground(NOTIFICATION_ID, notification)
		}
	}

	override fun onStartCommand(intent: Intent?, flags: Int, startId: Int): Int {
		if (intent?.action == ACTION_STOP) {
			exerciseClient.endExerciseAsync().addListener({
				publishSnapshot(active = false)
				exerciseClient.clearUpdateCallbackAsync(exerciseCallback)
				stopForeground(STOP_FOREGROUND_REMOVE)
				stopSelf()
			}, callbackExecutor)
			return START_NOT_STICKY
		}

		val capabilitiesFuture = exerciseClient.getCapabilitiesAsync()
		capabilitiesFuture.addListener({
			try {
				val capabilities = capabilitiesFuture.get()
				if (!capabilities.supportedExerciseTypes.contains(ExerciseType.WALKING)) {
					stopWithUnavailableSensor()
					return@addListener
				}
				val walking = capabilities.getExerciseTypeCapabilities(ExerciseType.WALKING)
				if (!walking.supportedDataTypes.contains(DataType.HEART_RATE_BPM)) {
					stopWithUnavailableSensor()
					return@addListener
				}

				exerciseClient.setUpdateCallback(exerciseCallback)
				val config = ExerciseConfig.builder(ExerciseType.WALKING)
					.setDataTypes(setOf(DataType.HEART_RATE_BPM))
					.setIsGpsEnabled(false)
					.build()
				val startFuture = exerciseClient.startExerciseAsync(config)
				startFuture.addListener({
					try {
						startFuture.get()
						publishSnapshot(active = true)
						updateNotification("Canlı nabız · telefona aktarılıyor")
					} catch (_: Exception) {
						stopWithUnavailableSensor()
					}
				}, callbackExecutor)
			} catch (_: Exception) {
				stopWithUnavailableSensor()
			}
		}, callbackExecutor)
		return START_STICKY
	}

	private fun stopWithUnavailableSensor() {
		publishSnapshot(active = false)
		stopForeground(STOP_FOREGROUND_REMOVE)
		stopSelf()
	}

	private fun publishSnapshot(active: Boolean) {
		val timestamp = System.currentTimeMillis()
		val preferences = getSharedPreferences(PREFERENCES_NAME, MODE_PRIVATE).edit()
			.putBoolean(KEY_ACTIVE, active)
			.putLong(KEY_TIMESTAMP, timestamp)
		latestHeartRate?.let { preferences.putLong(KEY_HEART_RATE, it) }
		preferences.apply()

		val request = PutDataMapRequest.create(DATA_PATH).apply {
			dataMap.putBoolean(KEY_ACTIVE, active)
			dataMap.putLong(KEY_TIMESTAMP, timestamp)
			latestHeartRate?.let { dataMap.putLong(KEY_HEART_RATE, it) }
		}.asPutDataRequest().setUrgent()

		Wearable.getDataClient(this).putDataItem(request)
	}

	private fun createNotificationChannel() {
		if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.O) {
			val channel = NotificationChannel(CHANNEL_ID, "Canlı sağlık ölçümü", NotificationManager.IMPORTANCE_LOW)
			getSystemService(NotificationManager::class.java).createNotificationChannel(channel)
		}
	}

	private fun buildNotification(text: String): Notification =
		NotificationCompat.Builder(this, CHANNEL_ID)
			.setSmallIcon(android.R.drawable.ic_menu_info_details)
			.setContentTitle("TeleTip sağlık ölçümü")
			.setContentText(text)
			.setOngoing(true)
			.build()

	private fun updateNotification(text: String) {
		getSystemService(NotificationManager::class.java).notify(NOTIFICATION_ID, buildNotification(text))
	}

	override fun onBind(intent: Intent?): IBinder? = null

	companion object {
		const val ACTION_START = "com.companyname.teletipmaui.watch.START"
		const val ACTION_STOP = "com.companyname.teletipmaui.watch.STOP"
		const val PREFERENCES_NAME = "teletip_watch_health"
		const val KEY_ACTIVE = "exercise_active"
		const val KEY_HEART_RATE = "heart_rate_bpm"
		const val KEY_TIMESTAMP = "heart_rate_at"
		private const val DATA_PATH = "/teletip/live"
		private const val CHANNEL_ID = "teletip_live_health"
		private const val NOTIFICATION_ID = 7001
	}
}
