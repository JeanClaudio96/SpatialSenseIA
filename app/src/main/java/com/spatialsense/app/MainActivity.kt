package com.spatialsense.app

import android.Manifest
import android.app.Activity
import android.content.*
import android.content.pm.PackageManager
import android.content.ContentValues
import android.graphics.Canvas
import android.graphics.Color
import android.graphics.Paint
import android.hardware.Sensor
import android.hardware.SensorEvent
import android.hardware.SensorEventListener
import android.hardware.SensorManager
import android.location.Location
import android.location.LocationListener
import android.location.LocationManager
import android.net.wifi.WifiManager
import android.os.Bundle
import android.provider.MediaStore
import android.view.View
import android.widget.*
import java.text.SimpleDateFormat
import java.util.Date
import java.util.Locale

private data class FieldPlotPoint(val x: Float, val y: Float, val lux: Float)

class MainActivity : Activity(), SensorEventListener, LocationListener {
    private lateinit var sensorManager: SensorManager
    private lateinit var locationManager: LocationManager
    private lateinit var wifiManager: WifiManager
    private lateinit var luxText: TextView
    private lateinit var gpsText: TextView
    private lateinit var wifiText: TextView
    private lateinit var statusText: TextView
    private lateinit var widthInput: EditText
    private lateinit var lengthInput: EditText
    private lateinit var map: FieldMap
    private var lux = Float.NaN
    private var calibratedLux = 0.0
    private var factor = 1.0
    private var currentLocation: Location? = null
    private var collecting = false
    private val luxRows = mutableListOf<String>()
    private val wifiRows = mutableListOf<String>()
    private var receiver: BroadcastReceiver? = null
    private val stamp: String get() = SimpleDateFormat("yyyy-MM-dd HH:mm:ss", Locale.US).format(Date())

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        sensorManager = getSystemService(SENSOR_SERVICE) as SensorManager
        locationManager = getSystemService(LOCATION_SERVICE) as LocationManager
        wifiManager = applicationContext.getSystemService(WIFI_SERVICE) as WifiManager
        makeInterface()
        requestLocationPermission()
        listenWifi()
    }

    private fun makeInterface() {
        val scroll = ScrollView(this)
        val root = LinearLayout(this).apply {
            orientation = LinearLayout.VERTICAL
            setPadding(28, 24, 28, 36)
            setBackgroundColor(Color.rgb(13, 24, 36))
        }
        scroll.addView(root)
        setContentView(scroll)
        fun label(s: String, size: Float = 16f): TextView {
            return TextView(this).apply {
                text = s; textSize = size; setTextColor(Color.WHITE)
                setPadding(0, 10, 0, 10)
            }
        }
        fun section(s: String) { root.addView(label(s, 20f).apply { setTextColor(Color.rgb(65, 205, 220)) }) }
        fun button(s: String, action: () -> Unit) {
            root.addView(Button(this).apply { text = s; isAllCaps = false; setOnClickListener { action() } })
        }
        fun edit(hint: String, value: String = ""): EditText {
            return EditText(this).apply {
                this.hint = hint; setSingleLine(true); setText(value)
                setTextColor(Color.WHITE); setHintTextColor(Color.LTGRAY)
                setPadding(12, 8, 12, 8)
            }
        }

        root.addView(label("SPATIALSENSE", 28f).apply { setTextColor(Color.CYAN) })
        root.addView(label("Levantamento ambiental e mapeamento de campo", 13f))
        statusText = label("Preparando sensores…", 13f); root.addView(statusText)

        section("LUXMAP | ILUMINÂNCIA")
        luxText = label("Sensor de luminosidade: aguardando leitura", 22f); root.addView(luxText)
        root.addView(label("Calibração inicial: informe uma leitura do celular e a leitura simultânea do luxímetro.", 13f))
        val calibrationRow = LinearLayout(this).apply { orientation = LinearLayout.HORIZONTAL }
        val phoneRef = edit("Celular (lux)")
        val meterRef = edit("Luxímetro (lux)")
        calibrationRow.addView(phoneRef, LinearLayout.LayoutParams(0, -2, 1f))
        calibrationRow.addView(meterRef, LinearLayout.LayoutParams(0, -2, 1f))
        root.addView(calibrationRow)
        button("Aplicar referência de calibração") {
            val a = phoneRef.text.toString().toDoubleOrNull()
            val b = meterRef.text.toString().toDoubleOrNull()
            if (a == null || b == null || a <= 0 || b < 0) toast("Informe duas leituras válidas.")
            else { factor = b / a; calibratedLux = lux * factor; luxText.text = luxLine(); toast("Fator inicial de calibração aplicado.") }
        }
        root.addView(label("A calibração multiponto e a curva de correção serão aprimoradas na próxima etapa.", 12f))

        section("CONFIGURAÇÃO DO CAMPO")
        val dimensions = LinearLayout(this).apply { orientation = LinearLayout.HORIZONTAL }
        widthInput = edit("Largura (m)", "60")
        lengthInput = edit("Comprimento (m)", "100")
        dimensions.addView(widthInput, LinearLayout.LayoutParams(0, -2, 1f))
        dimensions.addView(lengthInput, LinearLayout.LayoutParams(0, -2, 1f))
        root.addView(dimensions)
        root.addView(label("Toque no campo para marcar pontos de referência manualmente.", 13f))
        map = FieldMap()
        root.addView(map, LinearLayout.LayoutParams(-1, 520))
        map.onPoint = { x, y ->
            val w = widthInput.text.toString().toDoubleOrNull() ?: 60.0
            val l = lengthInput.text.toString().toDoubleOrNull() ?: 100.0
            saveLuxPoint("MANUAL", x * w, y * l)
        }
        button("Iniciar levantamento (GPS + luminosidade)") {
            collecting = true
            requestGps()
            statusText.text = "Levantamento ativo. Caminhe com o telefone na posição constante."
        }
        button("Pausar levantamento") {
            collecting = false
            try { locationManager.removeUpdates(this) } catch (_: Exception) {}
            statusText.text = "Pausado. Pontos registrados: " + luxRows.size
        }
        button("Registrar ponto GPS agora") { saveLuxPoint("GPS", Double.NaN, Double.NaN) }
        button("Exportar levantamento de luminosidade (CSV)") { exportCsv("SpatialSense_Lux.csv", "timestamp,origem,lux_sensor,lux_calibrado,latitude,longitude,precisao_gps_m,x_campo_m,y_campo_m\n" + luxRows.joinToString("\n")) }

        section("WIFIMAP | INTENSIDADE DE REDES")
        wifiText = label("Nenhuma leitura Wi-Fi realizada.", 14f); root.addView(wifiText)
        button("Atualizar redes próximas") { scanWifi() }
        button("Exportar leituras Wi-Fi (CSV)") { exportCsv("SpatialSense_WiFi.csv", "timestamp,ssid,bssid,rssi_dbm,frequencia_mhz\n" + wifiRows.joinToString("\n")) }

        section("DIAGNÓSTICO DO APARELHO")
        button("Verificar sensores disponíveis") { diagnostics() }
        gpsText = label("GPS: aguardando permissão/localização", 13f); root.addView(gpsText)
        root.addView(label("Nota técnica: GPS de celular pode errar vários metros. O mapa manual usa as dimensões do campo; o GPS será uma referência complementar. O sensor de luz do telefone não é um luxímetro certificado.", 12f))
    }

    private fun requestLocationPermission() {
        val missing = arrayOf(Manifest.permission.ACCESS_FINE_LOCATION, Manifest.permission.ACCESS_COARSE_LOCATION)
            .filter { checkSelfPermission(it) != PackageManager.PERMISSION_GRANTED }
        if (missing.isNotEmpty()) requestPermissions(missing.toTypedArray(), 10)
    }

    override fun onResume() {
        super.onResume()
        sensorManager.getDefaultSensor(Sensor.TYPE_LIGHT)?.let {
            sensorManager.registerListener(this, it, SensorManager.SENSOR_DELAY_UI)
        }
    }

    override fun onPause() {
        super.onPause()
        sensorManager.unregisterListener(this)
        try { locationManager.removeUpdates(this) } catch (_: Exception) {}
    }

    override fun onSensorChanged(event: SensorEvent) {
        if (event.sensor.type == Sensor.TYPE_LIGHT) {
            lux = event.values[0]
            calibratedLux = lux * factor
            runOnUiThread {
                luxText.text = luxLine()
                if (collecting) saveLuxPoint("AUTO", Double.NaN, Double.NaN)
            }
        }
    }

    private fun luxLine(): String {
        if (lux.isNaN()) return "Sensor de luminosidade indisponível"
        return String.format(Locale.US, "%.1f lux bruto | %.1f lux corrigido", lux, calibratedLux)
    }

    override fun onAccuracyChanged(sensor: Sensor?, accuracy: Int) {}

    private fun saveLuxPoint(source: String, x: Double, y: Double) {
        if (lux.isNaN()) { toast("O sensor de luminosidade ainda não forneceu leitura."); return }
        val loc = currentLocation
        val row = listOf(
            stamp, source, lux.toString(), calibratedLux.toString(),
            loc?.latitude?.toString() ?: "", loc?.longitude?.toString() ?: "",
            loc?.accuracy?.toString() ?: "", x.toString(), y.toString()
        ).joinToString(",")
        luxRows.add(row)
        if (!x.isNaN() && !y.isNaN()) map.addManualPoint((x / (widthInput.text.toString().toDoubleOrNull() ?: 60.0)).toFloat(), (y / (lengthInput.text.toString().toDoubleOrNull() ?: 100.0)).toFloat(), calibratedLux.toFloat())
        statusText.text = "Medição " + luxRows.size + " registrada (" + source + ")."
    }

    private fun requestGps() {
        if (checkSelfPermission(Manifest.permission.ACCESS_FINE_LOCATION) != PackageManager.PERMISSION_GRANTED) {
            requestLocationPermission()
            toast("Autorize a localização para usar o GPS.")
            return
        }
        try {
            locationManager.requestLocationUpdates(LocationManager.GPS_PROVIDER, 1500L, 0f, this)
            locationManager.getLastKnownLocation(LocationManager.GPS_PROVIDER)?.let { onLocationChanged(it) }
        } catch (e: Exception) { gpsText.text = "GPS indisponível: " + e.message }
    }

    override fun onLocationChanged(location: Location) {
        currentLocation = location
        gpsText.text = String.format(Locale.US, "GPS: %.6f, %.6f | precisão ±%.1f m", location.latitude, location.longitude, location.accuracy)
    }
    @Deprecated("Deprecated by Android") override fun onStatusChanged(provider: String?, status: Int, extras: Bundle?) {}
    override fun onProviderEnabled(provider: String) {}
    override fun onProviderDisabled(provider: String) {}

    private fun listenWifi() {
        receiver = object : BroadcastReceiver() {
            override fun onReceive(context: Context?, intent: Intent?) {
                val results = try { wifiManager.scanResults } catch (_: Exception) { emptyList() }
                val now = stamp
                results.forEach { r ->
                    wifiRows.add(listOf(now, r.SSID.replace(",", " "), r.BSSID, r.level.toString(), r.frequency.toString()).joinToString(","))
                }
                wifiText.text = if (results.isEmpty()) "Android não retornou redes. Confira localização, permissões e limite de varreduras."
                else results.sortedByDescending { it.level }.take(20).joinToString("\n") {
                    (if (it.SSID.isBlank()) "(rede oculta)" else it.SSID) + " | " + it.level + " dBm | " + it.frequency + " MHz"
                }
            }
        }
        val filter = IntentFilter(WifiManager.SCAN_RESULTS_AVAILABLE_ACTION)
        if (android.os.Build.VERSION.SDK_INT >= 33) registerReceiver(receiver, filter, Context.RECEIVER_NOT_EXPORTED)
        else @Suppress("DEPRECATION") registerReceiver(receiver, filter)
    }

    private fun scanWifi() {
        if (checkSelfPermission(Manifest.permission.ACCESS_FINE_LOCATION) != PackageManager.PERMISSION_GRANTED) {
            requestLocationPermission(); toast("Autorize localização para consultar redes Wi-Fi."); return
        }
        try {
            val accepted = wifiManager.startScan()
            wifiText.text = if (accepted) "Varredura solicitada. Aguardando o Android…" else
                "O Android limitou uma nova varredura; mostrando resultados em cache."
            if (!accepted) showWifiCache()
        } catch (e: Exception) { wifiText.text = "Falha ao consultar Wi-Fi: " + e.message }
    }

    private fun showWifiCache() {
        val results = try { wifiManager.scanResults } catch (_: Exception) { emptyList() }
        wifiText.text = results.sortedByDescending { it.level }.take(20).joinToString("\n") {
            (if (it.SSID.isBlank()) "(rede oculta)" else it.SSID) + " | " + it.level + " dBm"
        }
    }

    private fun diagnostics() {
        val types = listOf(
            Sensor.TYPE_LIGHT to "Luminosidade",
            Sensor.TYPE_ACCELEROMETER to "Acelerômetro",
            Sensor.TYPE_GYROSCOPE to "Giroscópio",
            Sensor.TYPE_MAGNETIC_FIELD to "Campo magnético",
            Sensor.TYPE_AMBIENT_TEMPERATURE to "Temperatura ambiente",
            Sensor.TYPE_PRESSURE to "Pressão"
        )
        val report = types.joinToString("\n") { pair ->
            pair.second + ": " + if (sensorManager.getDefaultSensor(pair.first) != null) "disponível" else "não detectado"
        }
        android.app.AlertDialog.Builder(this).setTitle("Sensores detectados").setMessage(report).setPositiveButton("OK", null).show()
    }

    private fun exportCsv(name: String, csv: String) {
        try {
            val values = ContentValues().apply {
                put(MediaStore.Downloads.DISPLAY_NAME, name)
                put(MediaStore.Downloads.MIME_TYPE, "text/csv")
                put(MediaStore.Downloads.RELATIVE_PATH, "Download/SpatialSense")
            }
            val uri = contentResolver.insert(MediaStore.Downloads.EXTERNAL_CONTENT_URI, values)
                ?: throw IllegalStateException("Não foi possível criar arquivo")
            contentResolver.openOutputStream(uri)?.use { it.write(csv.toByteArray(Charsets.UTF_8)) }
            toast("CSV salvo em Downloads/SpatialSense/" + name)
        } catch (e: Exception) { toast("Erro na exportação: " + e.message) }
    }

    private fun toast(message: String) = Toast.makeText(this, message, Toast.LENGTH_LONG).show()

    override fun onDestroy() {
        super.onDestroy()
        try { receiver?.let { unregisterReceiver(it) } } catch (_: Exception) {}
    }

    inner class FieldMap : View(this) {
        var onPoint: ((Float, Float) -> Unit)? = null
        private val paint = Paint(Paint.ANTI_ALIAS_FLAG)
        private val values = mutableListOf<FieldPlotPoint>()
        fun addManualPoint(x: Float, y: Float, lux: Float) { values.add(FieldPlotPoint(x.coerceIn(0f,1f), y.coerceIn(0f,1f), lux)); invalidate() }
        override fun onDraw(canvas: Canvas) {
            super.onDraw(canvas)
            val w = width.toFloat(); val h = height.toFloat()
            paint.color = Color.rgb(24, 91, 60); canvas.drawRect(0f, 0f, w, h, paint)
            paint.color = Color.WHITE; paint.style = Paint.Style.STROKE; paint.strokeWidth = 2f
            canvas.drawRect(12f, 12f, w - 12f, h - 12f, paint)
            for (i in 1..4) canvas.drawLine(12f + (w - 24f) * i / 5f, 12f, 12f + (w - 24f) * i / 5f, h - 12f, paint)
            for (i in 1..3) canvas.drawLine(12f, 12f + (h - 24f) * i / 4f, w - 12f, 12f + (h - 24f) * i / 4f, paint)
            paint.style = Paint.Style.FILL; paint.textSize = 14f; canvas.drawText("TOQUE PARA MARCAR PONTOS", 20f, 30f, paint)
            values.forEach { point ->
                val px = 12f + (w - 24f) * point.x
                val py = 12f + (h - 24f) * point.y
                paint.color = when { point.lux < 50f -> Color.BLUE; point.lux < 150f -> Color.GREEN; point.lux < 300f -> Color.YELLOW; else -> Color.RED }
                canvas.drawCircle(px, py, 9f, paint)
            }
        }
        override fun onTouchEvent(event: android.view.MotionEvent): Boolean {
            if (event.action == android.view.MotionEvent.ACTION_UP) {
                val nx = (event.x / width).coerceIn(0f, 1f)
                val ny = (event.y / height).coerceIn(0f, 1f)
                onPoint?.invoke(nx, ny); return true
            }
            return true
        }
    }
}
