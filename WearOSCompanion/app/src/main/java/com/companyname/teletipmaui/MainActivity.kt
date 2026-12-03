package com.companyname.teletipmaui

import android.Manifest
import android.app.Activity
import android.content.Intent
import android.content.pm.PackageManager
import android.os.Build
import android.os.Bundle
import android.os.Handler
import android.os.Looper
import android.view.Gravity
import android.view.ViewGroup
import android.widget.Button
import android.widget.LinearLayout
import android.widget.TextView
import android.widget.Toast
import androidx.core.content.ContextCompat

class MainActivity : Activity() {
    private lateinit var status: TextView
    private val uiHandler = Handler(Looper.getMainLooper())
    private val refreshStatus = object : Runnable {
        override fun run() {
            val snapshot = getSharedPreferences(WatchExerciseService.PREFERENCES_NAME, MODE_PRIVATE)
            val active = snapshot.getBoolean(WatchExerciseService.KEY_ACTIVE, false)
            val heartRate = snapshot.getLong(WatchExerciseService.KEY_HEART_RATE, 0)
            status.text = when {
                active && heartRate > 0 -> "Canlı nabız\n$heartRate bpm"
                active -> "Saat sensörü hazırlanıyor…"
                else -> "Ölçüm durduruldu"
            }
            uiHandler.postDelayed(this, 1000)
        }
    }

    override fun onCreate(savedInstanceState: Bundle?) {
		super.onCreate(savedInstanceState)

		val layout = LinearLayout(this).apply {
			orientation = LinearLayout.VERTICAL
			gravity = Gravity.CENTER
			setPadding(24, 28, 24, 28)
		}
		status = TextView(this).apply {
			text = "TeleTip · Galaxy Watch"
			textSize = 17f
			gravity = Gravity.CENTER
		}
		val ecgInfo = TextView(this).apply {
			text = "EKG ve ritim bildirimi\nEKG kaydı ve düzensiz ritim bildirimi Samsung Health üzerinden yapılır. TeleTip Health Services API'si EKG dalga formunu veya bu bildirimi dışarı aktarmaz. Özellik kullanılabilirliği ülke ve cihaz desteğine bağlıdır."
			textSize = 12f
			gravity = Gravity.CENTER
			setPadding(8, 24, 8, 8)
		}
		val samsungHealth = Button(this).apply {
			text = "Samsung Health'i aç"
			setOnClickListener { openSamsungHealth() }
		}
		val start = Button(this).apply {
			text = "Canlı nabzı başlat"
			setOnClickListener { requestHealthPermissions() }
		}
		val stop = Button(this).apply {
			text = "Ölçümü durdur"
			setOnClickListener {
				startService(Intent(this@MainActivity, WatchExerciseService::class.java).setAction(WatchExerciseService.ACTION_STOP))
				status.text = "Ölçüm durduruldu"
			}
		}
		layout.addView(status, LinearLayout.LayoutParams(ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT))
		layout.addView(ecgInfo, LinearLayout.LayoutParams(ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT))
		layout.addView(samsungHealth, LinearLayout.LayoutParams(ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT))
		layout.addView(start, LinearLayout.LayoutParams(ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT))
		layout.addView(stop, LinearLayout.LayoutParams(ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT))
        setContentView(layout)
    }

    override fun onResume() {
        super.onResume()
        uiHandler.post(refreshStatus)
    }

    override fun onPause() {
        uiHandler.removeCallbacks(refreshStatus)
        super.onPause()
    }

	private fun openSamsungHealth() {
		val intent = packageManager.getLaunchIntentForPackage("com.sec.android.app.shealth")
		if (intent == null) {
			Toast.makeText(this, "Samsung Health bu saatte bulunamadı.", Toast.LENGTH_LONG).show()
			return
		}
		startActivity(intent)
	}

	private fun requestHealthPermissions() {
		val required = mutableListOf(
			"android.permission.health.READ_HEART_RATE",
			Manifest.permission.ACTIVITY_RECOGNITION
		)
		if (Build.VERSION.SDK_INT >= 33) required.add(Manifest.permission.POST_NOTIFICATIONS)

		val missing = required.filter {
			ContextCompat.checkSelfPermission(this, it) != PackageManager.PERMISSION_GRANTED
		}
		if (missing.isEmpty()) {
			startMonitoring()
		} else {
			requestPermissions(missing.toTypedArray(), PERMISSION_REQUEST)
		}
	}

	override fun onRequestPermissionsResult(requestCode: Int, permissions: Array<out String>, grantResults: IntArray) {
		super.onRequestPermissionsResult(requestCode, permissions, grantResults)
		if (requestCode != PERMISSION_REQUEST) return

		if (grantResults.isNotEmpty() && grantResults.all { it == PackageManager.PERMISSION_GRANTED }) {
			startMonitoring()
		} else {
			status.text = "Canlı nabız için izinler gerekli"
		}
	}

	private fun startMonitoring() {
		val intent = Intent(this, WatchExerciseService::class.java).setAction(WatchExerciseService.ACTION_START)
		ContextCompat.startForegroundService(this, intent)
		status.text = "Saat sensörü hazırlanıyor…"
	}

	companion object {
		private const val PERMISSION_REQUEST = 41
	}
}
