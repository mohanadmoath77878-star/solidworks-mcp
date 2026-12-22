# فهرس أدوات الخادم في الحزمة الأحدث

هذا الفهرس مستخرج من ملفات المصدر داخل `solidworks-mcp-organized.zip` الذي أرسله المستخدم. عدد تعريفات الأدوات الفريدة في المصدر: **45 أداة**. هذا إحصاء لتعريفات الأدوات في الكود، وليس إثباتاً أن كل أداة تعمل على كل إصدار SOLIDWORKS؛ يلزم البناء والاختبار الحي.

## أدوات القراءة والتشخيص — 8

- `sw_diagnose` — تشخيص اتصال SOLIDWORKS والبيئة.
- `sw_connect` — الاتصال بالتطبيق.
- `sw_list_documents` — عرض المستندات المفتوحة.
- `sw_get_active_document` — معلومات المستند النشط.
- `sw_get_features` — قراءة شجرة الميزات.
- `sw_get_properties` — قراءة الخصائص.
- `sw_get_assembly_components` — قراءة مكونات التجميع.
- `sw_get_sketch_entities` — قراءة عناصر الاسكتش.

## إنشاء المستندات والتحرير — 24

- `sw_new_document`
- `sw_open_document`
- `sw_close_document`
- `sw_activate_document`
- `sw_save_document`
- `sw_export_document`
- `sw_select_by_id`
- `sw_clear_selection`
- `sw_set_view`
- `sw_start_sketch`
- `sw_end_sketch`
- `sw_sketch_add_geometry`
- `sw_add_sketch_dimension`
- `sw_extrude_boss`
- `sw_extrude_cut`
- `sw_add_fillet`
- `sw_add_chamfer`
- `sw_revolve`
- `sw_set_dimension`
- `sw_suppress_feature`
- `sw_set_property`
- `sw_rebuild`
- `sw_add_component`
- `sw_add_mate`

## التجميع والأتمتة — 4

- `sw_add_components_at_positions`
- `sw_get_component_tree`
- `sw_get_component_transforms`
- `sw_add_radial_components`

## الفحص الهندسي والكتلة — 3

- `sw_inspect_solid_bodies`
- `sw_get_solid_body_geometry`
- `sw_get_mass_properties`

## التصدير والبيانات الهندسية — 4

- `sw_export_assembly_bom_csv`
- `sw_export_pneumatic_connection_list`
- `sw_export_pneumatic_port_list`
- `sw_export_engineering_data`

## السجل الهوائي — 2

- `sw_register_pneumatic_port`
- `sw_register_pneumatic_connection`

## تنبيه مهم بشأن الدمج

المصدر الأحدث يحتوي ملفات الخادم الأساسية مثل `EditingTools.cs` و`ReadOnlyTools.cs` و`ToolRegistry.cs` و`Program.cs`، إلى جانب وحدات التوسعة. يجب التعامل معه كحزمة مشروع كاملة، وليس نسخ أسماء الأدوات فقط. لا تدمج ملفاً فوق ملف موجود قبل مقارنة النسخ، ولا تسجل الوحدات مرتين.

## فحوصات مطلوبة قبل اعتماد الحزمة

1. بناء نظيف باستخدام مكتبات Interop الخاصة بإصدار SOLIDWORKS على الجهاز المستهدف.
2. تشغيل فحص البروتوكول ومخططات الأدوات.
3. تشغيل تشخيص MCP ثم تجربة أدوات القراءة أولاً.
4. تجربة الإنشاء والحفظ على مستند اختبار جديد، لا على ملف المستخدم الأصلي.
5. تجربة التحرير والتجميع والتصدير كل مجموعة على حدة.
6. توثيق أي أخطاء API أو اختلافات بين SOLIDWORKS 2023 و2025.