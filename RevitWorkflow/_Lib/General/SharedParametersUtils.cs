#region Namespaces
using System;
using System.IO;
using System.Windows;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MessageBox = System.Windows.MessageBox;

using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.ApplicationServices;
using Application = Autodesk.Revit.ApplicationServices.Application;
using TaskDialog = Autodesk.Revit.UI.TaskDialog;
#endregion

namespace VSolution
{
    public class SharedParametersUtils
    {
        //=============================================================
        /// <summary>
        /// Add new Shared Parameter to Project.
        /// Tạo trực tiếp Shared Parameter từ project và các Shared Parameter này chưa được thêm trước đó.
        /// Chỉ tạo Shared Parameter cho 1 nhóm Category.
        /// </summary>
        public void AddNewSharedParameter(Document doc, Application app, string para_Name, 
            Boolean userModify, 
            BuiltInCategory builtInCategory,
#if RELEASE2018 || RELEASE2019 || RELEASE2020 || RELEASE2021 || RELEASE2022
            ParameterType parameterType,
            BuiltInParameterGroup builtInParameterGroup
#else
            ForgeTypeId parameterType,
            ForgeTypeId builtInParameterGroup
#endif
            )
        {
            #region
            // Lưu đường dẫn file SharedParameters gốc đang có sẵn
            string originalFile = app.SharedParametersFilename;

            // Tạo 1 file temp mới
            string tempFile = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "temp" + "_SharedParameters.txt");
            
            if (File.Exists(tempFile) == true) { File.Delete(tempFile); }
            
            using (System.IO.File.Create(tempFile)) { };

            try
            {
                app.SharedParametersFilename = tempFile;
                DefinitionFile sharedParameterFile = app.OpenSharedParameterFile();
                DefinitionGroups defGroups = sharedParameterFile.Groups;
                DefinitionGroup defGroup = defGroups.get_Item("Temp");
                if (defGroup == null) { defGroup = defGroups.Create("Temp"); }

                Definition para_New = defGroup.Definitions.get_Item(para_Name);
                if (para_New == null)
                {
                    // Create an instance definition in Definition Group Temp
                    ExternalDefinitionCreationOptions option = new ExternalDefinitionCreationOptions(para_Name, parameterType);
                    // Don't let the user modify the value, only the API
                    option.UserModifiable = userModify;
                    // Set tooltip
                    option.Description = para_Name;
                    para_New = defGroup.Definitions.Create(option);
                }

                Category category = doc.Settings.Categories.get_Item(builtInCategory);
                //Category category = Category.GetCategory(doc, (BuiltInCategory)(-2009000));
                CategorySet categorySet = app.Create.NewCategorySet();
                categorySet.Insert(category);

                // Instance Parameter
                InstanceBinding instanceBinding = app.Create.NewInstanceBinding(categorySet);

                // Type Parameter
                TypeBinding typeBinding = app.Create.NewTypeBinding(categorySet);

                using (Transaction trans = new Transaction(doc))
                {
                    trans.Start("Add Shared Parameter");

                    doc.ParameterBindings.Insert(para_New, instanceBinding, builtInParameterGroup);

                    trans.Commit();
                }
            }
            catch { }
            finally
            {
                // Delete TempFile
                System.IO.File.Delete(tempFile);
                //Reset to original file
                app.SharedParametersFilename = originalFile;
            }
            #endregion
        }

        //=============================================================
        /// <summary>
        /// Add Shared Parameter to Project from Existing file.
        /// Tạo Shared Parameter từ file SharedParameter.txt có sẵn.
        /// Chỉ tạo Shared Parameter cho 1 nhóm Category.
        /// </summary>
        public void AddSharedParameterFromExistingFile(Document doc, Application app, 
            string ExistingSharedParameters, 
            string group_Name, 
            string para_Name, 
            BuiltInCategory builtInCategory,
#if RELEASE2018 || RELEASE2019 || RELEASE2020 || RELEASE2021 || RELEASE2022
            BuiltInParameterGroup builtInParameterGroup)
#else
            ForgeTypeId builtInParameterGroup)
#endif
        {
            #region
            // Lưu đường dẫn file SharedParameters gốc đang có sẵn
            string originalFile = app.SharedParametersFilename;

            // Lấy file SharedParameters.txt có sẵn
            string tempFile = ExistingSharedParameters;
            
            if (!File.Exists(tempFile))
            {
                TaskDialog.Show("Warning", "Không thấy file SharedParameters!");
            }
            if (File.Exists(tempFile))
            {
                try
                {
                    app.SharedParametersFilename = tempFile;
                    REOPEN:
                    DefinitionFile sharedParameterFile = null;
                    try
                    {
                        sharedParameterFile = app.OpenSharedParameterFile();
                        if (sharedParameterFile == null) { goto REOPEN; }
                    }
                    catch (Exception ex)
                    {
                        goto REOPEN;
                    }
                    DefinitionGroups defGroups = sharedParameterFile.Groups;
                    DefinitionGroup defGroup = defGroups.get_Item(group_Name);
                    if (defGroup == null)
                    {
                        TaskDialog.Show("Warning", "Không thấy Group Parameter: " + group_Name);
                    }
                    if (defGroup != null)
                    {
                        Definition para_New = defGroup.Definitions.get_Item(para_Name);
                        if (para_New == null)
                        {
                            // nếu không có thì thông báo
                            TaskDialog.Show("Warning", "Không thấy Parameter: " + para_Name);
                        }
                        if (para_New != null)
                        {
                            Category category = doc.Settings.Categories.get_Item(builtInCategory);
                            CategorySet categorySet = app.Create.NewCategorySet();
                            categorySet.Insert(category);

                            // Instance Parameter
                            InstanceBinding instanceBinding = app.Create.NewInstanceBinding(categorySet);

                            // Type Parameter
                            TypeBinding typeBinding = app.Create.NewTypeBinding(categorySet);

                            using (Transaction trans = new Transaction(doc))
                            {
                                trans.Start("Add Shared Parameter");

                                doc.ParameterBindings.Insert(para_New, instanceBinding, builtInParameterGroup);

                                trans.Commit();
                            }
                        }
                    }
                }
                catch { }
            }
            //Reset to original file
            app.SharedParametersFilename = originalFile;
            #endregion
        }

        //=============================================================
        /// <summary>
        /// Add Shared Parameter to Project from Existing file.
        /// Tạo Shared Parameter từ file SharedParameter.txt có sẵn.
        /// Chỉ tạo Shared Parameter cho 1 nhóm Category.
        /// Thêm tính năng chọn Instance/Type và add cho Family.
        /// </summary>
        public void AddSharedParameterFromExistingFile2(Document doc, Application app,
            string ExistingSharedParameters,
            string group_Name,
            string para_Name,
            BuiltInCategory builtInCategory,
#if RELEASE2018 || RELEASE2019 || RELEASE2020 || RELEASE2021 || RELEASE2022
            BuiltInParameterGroup builtInParameterGroup,
#else
            ForgeTypeId builtInParameterGroup,
#endif
            bool isInstance)
        {
            #region
            // Lưu đường dẫn file SharedParameters gốc đang có sẵn
            string originalFile = app.SharedParametersFilename;

            // Lấy file SharedParameters.txt có sẵn
            string tempFile = ExistingSharedParameters;

            if (!File.Exists(tempFile))
            {
                TaskDialog.Show("Warning", "Không thấy file SharedParameters!");
            }
            if (File.Exists(tempFile))
            {
                try
                {
                    app.SharedParametersFilename = tempFile;
                REOPEN:
                    DefinitionFile sharedParameterFile = null;
                    try
                    {
                        sharedParameterFile = app.OpenSharedParameterFile();
                        if (sharedParameterFile == null) { goto REOPEN; }
                    }
                    catch (Exception ex)
                    {
                        goto REOPEN;
                    }
                    DefinitionGroups defGroups = sharedParameterFile.Groups;
                    DefinitionGroup defGroup = defGroups.get_Item(group_Name);
                    if (defGroup == null)
                    {
                        TaskDialog.Show("Warning", "Không thấy Group Parameter: " + group_Name);
                    }
                    if (defGroup != null)
                    {
                        Definition para_New = defGroup.Definitions.get_Item(para_Name);
                        if (para_New == null)
                        {
                            // nếu không có thì thông báo
                            TaskDialog.Show("Warning", "Không thấy Parameter: " + para_Name);
                        }
                        if (para_New != null)
                        {
                            Category category = doc.Settings.Categories.get_Item(builtInCategory);
                            CategorySet categorySet = app.Create.NewCategorySet();
                            categorySet.Insert(category);

                            // Instance Parameter
                            InstanceBinding instanceBinding = app.Create.NewInstanceBinding(categorySet);

                            // Type Parameter
                            TypeBinding typeBinding = app.Create.NewTypeBinding(categorySet);

                            using (Transaction trans = new Transaction(doc))
                            {
                                trans.Start("Add Shared Parameter");

                                if (!doc.IsFamilyDocument)
                                {
                                    if (isInstance)
                                    {
                                        doc.ParameterBindings.Insert(para_New, instanceBinding, builtInParameterGroup);
                                    }
                                    else
                                    {
                                        doc.ParameterBindings.Insert(para_New, typeBinding, builtInParameterGroup);
                                    }
                                }
                                else
                                {
                                    ExternalDefinition eDef = para_New as ExternalDefinition;
                                    doc.FamilyManager.AddParameter(eDef, builtInParameterGroup, true);
                                }

                                trans.Commit();
                            }
                        }
                    }
                }
                catch { }

            }
            //Reset to original file
            app.SharedParametersFilename = originalFile;
            #endregion
        }

        //=============================================================
        /// <summary>
        /// Add Shared Parameter to Project from Existing file.
        /// Tạo Shared Parameter từ file SharedParameter.txt có sẵn.
        /// Tạo Shared Parameter và gán cho tất cả Categories.
        /// </summary>
        public void AddSharedParameterFromExistingFileToAllCategories(Document doc, Application app,
            string ExistingSharedParameters,
            string group_Name,
            string para_Name,
#if RELEASE2018 || RELEASE2019 || RELEASE2020 || RELEASE2021 || RELEASE2022
            BuiltInParameterGroup builtInParameterGroup)
#else
            ForgeTypeId builtInParameterGroup)
#endif
        {
            #region
            // Lưu đường dẫn file SharedParameters gốc đang có sẵn
            string originalFile = app.SharedParametersFilename;

            // Lấy file SharedParameters.txt có sẵn
            string tempFile = ExistingSharedParameters;

            if (!File.Exists(tempFile))
            {
                MessageBox.Show("Không thấy file SharedParameters!", "Warning", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            if (File.Exists(tempFile))
            {
                try
                {
                    Categories categories = doc.Settings.Categories;

                    SortedList<string, Category> myCategories = new SortedList<string, Category>();
                    List<Category> lstCategories = new List<Category>();
                    foreach (Category cat in categories)
                    {
                        lstCategories.Add(cat);
                    }

                    app.SharedParametersFilename = tempFile;
                REOPEN:
                    DefinitionFile sharedParameterFile = null;
                    try
                    {
                        sharedParameterFile = app.OpenSharedParameterFile();
                        if (sharedParameterFile == null) { goto REOPEN; }
                    }
                    catch (Exception ex)
                    {
                        goto REOPEN;
                    }
                    DefinitionGroups defGroups = sharedParameterFile.Groups;
                    DefinitionGroup defGroup = defGroups.get_Item(group_Name);
                    if (defGroup == null)
                    {
                        MessageBox.Show("Không thấy Group Parameter: " + group_Name, "Warning", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                    if (defGroup != null)
                    {
                        Definition para_New = defGroup.Definitions.get_Item(para_Name);
                        InternalDefinition internalDef = para_New as InternalDefinition;
                        if (para_New == null)
                        {
                            // nếu không có thì thông báo
                            MessageBox.Show("Không thấy Parameter: " + para_Name, "Warning", MessageBoxButton.OK, MessageBoxImage.Warning);
                        }
                        if (para_New != null)
                        {
                            CategorySet categorySet = app.Create.NewCategorySet();
                            foreach (Category cat in lstCategories)
                            {
                                // Kiểm tra Category có cho phép add Parameter không
                                // Nếu không kiểm tra sẽ gây lỗi không tạo đc shared parameter
                                if (cat.AllowsBoundParameters)
                                {
                                    categorySet.Insert(cat);
                                }
                            }
                            // Instance Parameter
                            InstanceBinding instanceBinding = app.Create.NewInstanceBinding(categorySet);

                            // Type Parameter
                            TypeBinding typeBinding = app.Create.NewTypeBinding(categorySet);

                            Transaction trans = new Transaction(doc);
                            trans.Start("Add Shared Parameter");
                            try
                            {
                                doc.ParameterBindings.Insert(para_New, instanceBinding, builtInParameterGroup);
                                trans.Commit();
                            }
                            catch
                            {
                                trans.Commit();
                            }

                            // Set Values can vary by group instance.
                            SetVaryBetweenGroups(doc, para_Name, true);
                        }
                    }
                }
                catch { }
            }
            //Reset to original file
            app.SharedParametersFilename = originalFile;
            #endregion
        }

        //=============================================================
        /// <summary>
        /// Add Shared Parameter to Category of Element.
        /// Duyệt qua đối tượng.
        /// Thêm mới SharedParameter cho Category của đối tượng nếu đối tượng và Project chưa có.
        /// Thêm Category vào CategorySet của SharedPrameter nếu Project đã có SharedParameter và Category của đối tượng chưa có.
        /// Function này chỉ dùng với file SharedParameters.txt đã được tạo sẵn.
        /// </summary>
        public void AddSharedParameterElement(Document doc, Application app, 
            string ExistingSharedParameters, 
            string group_Name, 
            string para_Name,
#if RELEASE2018 || RELEASE2019 || RELEASE2020 || RELEASE2021 || RELEASE2022
            BuiltInParameterGroup builtInParameterGroup,
#else
            ForgeTypeId builtInParameterGroup,
#endif
            Element element)
        {
            #region
            // Lưu đường dẫn file SharedParameters gốc đang có sẵn
            string originalFile = app.SharedParametersFilename;

            // Lấy file SharedParameters.txt có sẵn
            string tempFile = ExistingSharedParameters;

            if (!File.Exists(tempFile))
            {
                MessageBox.Show("Không thấy file SharedParameters!", "Warning", MessageBoxButton.OK, MessageBoxImage.Warning);
            }

            if (File.Exists(tempFile))
            {
                app.SharedParametersFilename = tempFile;
                REOPEN:
                DefinitionFile sharedParameterFile = null;
                try
                {
                    sharedParameterFile = app.OpenSharedParameterFile();
                    if (sharedParameterFile == null) { goto REOPEN; }
                }
                catch (Exception ex)
                {
                    goto REOPEN;
                }
                DefinitionGroups defGroups = sharedParameterFile.Groups;
                DefinitionGroup defGroup = defGroups.get_Item(group_Name); 
                if (defGroup == null)
                {
                    // nếu không có thì thông báo
                    MessageBox.Show("Không thấy Group Parameter: " + group_Name, "Warning", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
                if (defGroup != null)
                {
                    Definition para_New = defGroup.Definitions.get_Item(para_Name); 

                    if (para_New == null)
                    {
                        // nếu không có thì thông báo
                        MessageBox.Show("Không thấy Parameter: " + para_Name, "Warning", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                    else
                    {
                        using (Transaction trans = new Transaction(doc))
                        {
                            trans.Start("Add Shared Parameter");
                            try
                            {
                                SharedParametersUtils sharedParameter = new SharedParametersUtils();
                                List<SharedParametersUtils.ProjectParametersData> projectParametersData = sharedParameter.GetProjectParametersData(doc);

                                bool check_Parameter_Existence = false;
                                ProjectParametersData projectParameterData0 = null;
                                // Tạo CategorySet mới
                                CategorySet categorySet = app.Create.NewCategorySet();

                                // Duyệt từng Project Parameter trong danh sách tất cả Project Parameters,
                                // và kiểm tra Parameter đã có trong Project chưa.
                                foreach (SharedParametersUtils.ProjectParametersData projectParameterData in projectParametersData)
                                {
                                    if (projectParameterData.Name == para_Name)
                                    {
                                        check_Parameter_Existence = true;
                                        projectParameterData0 = projectParameterData;
                                    }
                                }

                                // Nếu Parameter của đối tượng "Para_Name" đã có trong Project Parameter
                                if (check_Parameter_Existence == true)
                                {
                                    // Trả về CategorySet của Project Parameter vừa chọn trong danh sách
                                    categorySet = projectParameterData0.Binding.Categories;

                                    // Project đã có Parameter nhưng đối tượng chưa có thì thêm Category vào CategorySet cho đối tượng
                                    if (!categorySet.Contains(element.Category))
                                    {
                                        // Thêm Category của đối tượng vào danh sách CategorySet có sẵn
                                        categorySet.Insert(element.Category);

                                        // Instance Parameter
                                        InstanceBinding instanceBinding = app.Create.NewInstanceBinding(categorySet);

                                        // Nếu Shared Parameter đã tồn tại thì dùng ReInsert để thêm
                                        // ReInsert không thể thêm mới
                                        doc.ParameterBindings.ReInsert(para_New, instanceBinding, builtInParameterGroup);
                                    }
                                }

                                // Nếu Parameter của đối tượng "Para_Name" chưa có trong Project Parameter
                                if (check_Parameter_Existence == false)
                                {
                                    // Thêm Category vào Category Set đã tạo ở trên
                                    categorySet.Insert(element.Category);

                                    // Instance Parameter
                                    InstanceBinding instanceBinding = app.Create.NewInstanceBinding(categorySet);

                                    doc.ParameterBindings.Insert(para_New, instanceBinding, builtInParameterGroup);
                                }
                            }
                            catch { }
                            trans.Commit();
                        }
                    }
                }
                //Reset to original file
                app.SharedParametersFilename = originalFile;
                #endregion
            }
        }

        //=============================================================
        // Get all Project Parameters
        public class ProjectParametersData
        {
            public Definition Definition = null;
            public ElementBinding Binding = null;
            public string Name = null;                // Needed because accsessing the Definition later may produce an error.
            public bool IsSharedStatusKnown = false;  // Will probably always be true when the data is gathered
            public bool IsShared = false;
            public string GUID = null;
        }

        public List<ProjectParametersData> GetProjectParametersData(Document doc)
        {
            if (doc == null)
            {
                throw new ArgumentNullException("doc");
            }

            if (doc.IsFamilyDocument)
            {
                throw new Exception("doc can not be a family document.");
            }

            List<ProjectParametersData> result = new List<ProjectParametersData>();

            BindingMap map = doc.ParameterBindings;
            DefinitionBindingMapIterator it = map.ForwardIterator();
            it.Reset();
            while (it.MoveNext())
            {
                ProjectParametersData newProjectParameterData = new ProjectParametersData();

                newProjectParameterData.Definition = it.Key;
                newProjectParameterData.Name = it.Key.Name;
                newProjectParameterData.Binding = it.Current as ElementBinding;

                result.Add(newProjectParameterData);
            }
            return result;
        }

        //=============================================================
        /// <summary>
        /// Set Values can vary by group instance.
        /// </summary>
        public void SetVaryBetweenGroups(Document doc, string parameterName, bool isAllow)
        {
            BindingMap bm = doc.ParameterBindings;
            DefinitionBindingMapIterator it = bm.ForwardIterator();

            Transaction trans = new Transaction(doc, "SetAllowVaryBetweenGroups");
            trans.Start();
            while (it.MoveNext())
            {
                try
                {
                    Definition def = it.Key;
                    if (def.Name == parameterName)
                    {
                        InternalDefinition internalDefinition = def as InternalDefinition;
                        if (internalDefinition != null)
                        {
                            internalDefinition.SetAllowVaryBetweenGroups(doc, isAllow);
                        }
                    }
                }
                catch (Exception e)
                {
                    continue;
                }
            }
            trans.Commit();
        }

        //=============================================================
    }
}