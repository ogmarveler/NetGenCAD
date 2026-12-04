 
# ![Logo](Assets/Images/logo.png) NetGenCAD Object Designer Guide
###### 
#### Description
* Welcome to the NetGenCAD Designer Guide! This tutorial covers the basics of defining and generating custom objects used in OpenSCAD. 
* You'll need to **create a custom axis first using the Custom Axis Guide** before creating objects with this guide.
###### 
#### Types of Solids Available
* **Cube** - default aligned on 0,0,0 axes. Can be offset with Adjust X, Y, Z values.
* **Cylinder** - all cylinders are aligned on 0,0,0 axes, with center point at center of circle.
* **Polyhedron** - created in Shape Designer, and multiple polyhedrons can be used within Object Designer.
* **Rounded Cube** - Minkowski rounding using offsets to align to 0,0,0 axes
* **Rounded Cylinder** - Minkowski rounding using offsets to align to 0,0,0 axes. Center is center of circle.
* **Sphere** - all spheres are aligned on the 0,0,0 axes, with center point of the sphere at 0,0,0.
* **Surface** - import from png or dat file. Default aligned on 0,0,0 axes or can be offset with translate.
* **Text** - create 3D text using OpenSCAD text function with approximate bounding box dimensions.

###### 
#### Solid Adjustments Available
* **Rotate** - rotate along X, Y, and/or Z axis when creating/updating a solid
* **Scale** - scale along X, Y, and/or Z axis when importing an image or dat file
* **Translate** - place the solid at specified position, along X, Y, and/or Z axis
* **Color** - apply color to the solid being created/updated
* **Alpha** - apply transparency to the solid being created/updated
* **Layer** - exclusive NetGenCAD feature for specifying solid difference or intersections

###### 
#### Object Adjustments Available
* **Mirror** - mirror along X, Y, and/or Z axis when exporting or viewing the object
* **Copy** - create duplicates of the object being created/updated
* **Render** - applies optimized rendering of solids before viewing or exporting the object
* **Export** - export the object as an STL file for 3D printing or other uses

###### 
#### Layout of Custom Object Designer
* 5 main sections: apply custom axis, create new object / import existing one, inputs for new solids, list of solids in an object, and Modules containing the solids. 
* Once a solid is added to the object, it will appear in the Solids table. Solids can be viewed within Modules, which define how they interact with each other. 
* To view the object in OpenSCAD, simply click the **View Output** button, which will open the corresponding SCAD file. 
* To export the object as an STL file, select the **Export?** option.
* When making changes, be sure to click the **Update All Modules** button and/or **View Output** to refresh the object.

###### 
#### Rendering/Previewing the Object in OpenSCAD
###### 
* The object, along with any solids, is stored in a **Scad/Solids** folder that is included with the application. The main solid modules are in **object.scad**. 
* **Rendering the axis is optional, based on your use case.** However, this can SIGNIFICANTLY INCREASE render time. It is mainly used for development. 
* Click the **Remove Axis** within the object.scad file to comment out the axis. If exporting to STL, this will be done automatically. 
* If building a ruler or some form of 1D or 2D measurement, then this is would be an example of why you would include the axis in rendering before final output.
###### 
###### 
<![DesignerObject](Assets/Images/hydraCollectorCreate.png)>
###### 
###### 
## Apply a Custom Axis
###### 
| Steps                                                                         | Requirements / Options                  | Default Value |
| ----------------------------------------------------------------------------- |:---------------------------------------:|:-------------:|
| 1. Open **Create** menu, select **Create New Object**                         |                                         |               |
| 2. Select an **Axis Type** to filter saved axes                               |       Metric (mm) or Imperial (in)      | Metric (mm)   |
| 3. Choose a saved axis in **Select Axis**                                     |     Dark or Light X x Y x Z mm or in    | <required>    |
| 4. Enter numeric **Adjust X** (moves start point)                             |     Units displayed in mm or inches     | Optional, 0   |
| 5. Enter numeric **Adjust Y** (moves start point)                             |     Units displayed in mm or inches     | Optional, 0   |
| 6. Enter numeric **Adjust Z** (moves start point)                             |     Units displayed in mm or inches     | Optional, 0   |
###### 
###### 
## Creating A New Object
###### 
| Steps                                                                         | Requirements / Options                  | Default Value |
| ----------------------------------------------------------------------------- |:---------------------------------------:|:-------------:|
| 7. Enter an **Object Name** (main identifier)                                 |           <Set Object Name>             | <required>    |
| 8. Select a **Unit Type** (Imperial or Metric)                                |       Metric (mm) or Imperial (in)      | Metric (mm)   |
| 9. Select a **Solid Type** for the object                                     |    Cube, Rounded Cube, Cylinder, etc.   | <required>    |
| 10. Enter a **Solid Description** for the solid                               |        <Set Object Description>         | <required>    |
| 11. Select an **Apply To** type (Union, etc.)                                 |    Union or Difference or Intersection  | Union         |
###### 
###### 
## Setting Inputs for New Solid: Cube and Rounded Cube
###### 
| Steps                                                                         | Requirements / Options                  | Default Value |
| ----------------------------------------------------------------------------- |:---------------------------------------:|:-------------:|
| 12. Select a preset for width or height                                       |     Rack Width or Rack Height           | Optional      |
| 13. Enter numeric **Length** (X Axis, from 0 origin)                          |     Units displayed in mm or inches     | <required>    |
| 14. Enter numeric **Width** (Y Axis, from 0 origin)                           |     Units displayed in mm or inches     | <required>    |
| 15. Enter numeric **Height** (Z Axis, from 0 origin)                          |     Units displayed in mm or inches     | <required>    |
| 16. Enter numeric **Thickness** for hollow solids                             |     Units displayed in mm or inches     | Optional      |
| 17. Enter numeric **X Offset** (start point)                                  |     Units displayed in mm or inches     | Optional, 0   |
| 18. Enter numeric **Y Offset** (start point)                                  |     Units displayed in mm or inches     | Optional, 0   |
| 19. Enter numeric **Z Offset** (start point)                                  |     Units displayed in mm or inches     | Optional, 0   |
| 20. Enter numeric **Rotate X** (0-360°)                                       |     Units displayed in degrees (°)      | Optional, 0°  |
| 21. Enter numeric **Rotate Y** (0-360°)                                       |     Units displayed in degrees (°)      | Optional, 0°  |
| 22. Enter numeric **Rotate Z** (0-360°)                                       |     Units displayed in degrees (°)      | Optional, 0°  |
| 23. Select **Hex** to enable hex color input                                  |       6 digit hex code                  | Optional      |
| 24. Select **Color** for the solid                                            |       OpenSCAD Colors                   | Optional, Silver |
| 25. Enter numeric **Alpha** (color opacity)                                   |       0 - 1                             | Optional, 1   |
| 26. Enter numeric **Layer** (module for the solid)                            |                                         | Optional, 0   |
###### 
###### 
## Setting Inputs for New Solid: Cylinder and Rounded Cylinder
###### 
| Steps                                                                         | Requirements / Options                  | Default Value |
| ----------------------------------------------------------------------------- |:---------------------------------------:|:-------------:|
| 12. Select a preset for cylinder radius or height                             |     Screw Size or Screw Type            | Optional      |
| 13. Enter numeric **Radius** (center to outer edge)                           |     Units displayed in mm or inches     | <required>    |
| 14. Enter numeric **Radius1** (center to outer edge)                          |     Units displayed in mm or inches     | Optional      |
| 15. Enter numeric **Radius2** (center to inner edge)                          |     Units displayed in mm or inches     | Optional      |
| 16. Enter numeric **Height** (Z Axis, from 0 origin)                          |     Units displayed in mm or inches     | <required>    |
| 17. Enter numeric **X Offset** (start point)                                  |     Units displayed in mm or inches     | Optional, 0   |
| 18. Enter numeric **Y Offset** (start point)                                  |     Units displayed in mm or inches     | Optional, 0   |
| 19. Enter numeric **Z Offset** (start point)                                  |     Units displayed in mm or inches     | Optional, 0   |
| 20. Enter numeric **Rotate X** (0-360°)                                       |     Units displayed in degrees (°)      | Optional, 0°  |
| 21. Enter numeric **Rotate Y** (0-360°)                                       |     Units displayed in degrees (°)      | Optional, 0°  |
| 22. Enter numeric **Rotate Z** (0-360°)                                       |     Units displayed in degrees (°)      | Optional, 0°  |
| 23. Select **Hex** to enable hex color input                                  |       6 digit hex code                  | Optional      |
| 24. Select **Color** for the solid                                            |       OpenSCAD Colors                   | Optional, Silver |
| 25. Enter numeric **Alpha** (color opacity)                                   |       0 - 1                             | Optional, 1   |
| 26. Enter numeric **Layer** (module for the solid)                            |                                         | Optional, 0   |
###### 
###### 
## Setting Inputs for New Solid: Polyhedron
###### 
| Steps                                                                         | Requirements / Options                  | Default Value |
| ----------------------------------------------------------------------------- |:---------------------------------------:|:-------------:|
| 12. Choose from **Available Shapes** to import                                |                                         | <required>    |
| 13. Enter **Convexity** (1 or greater)                                        |     From 1 or greater                   | 1             |
| 14. Enter numeric **X Offset** (start point)                                  |     Units displayed in mm or inches     | Optional, 0   |
| 15. Enter numeric **Y Offset** (start point)                                  |     Units displayed in mm or inches     | Optional, 0   |
| 16. Enter numeric **Z Offset** (start point)                                  |     Units displayed in mm or inches     | Optional, 0   |
| 17. Enter numeric **Rotate X** (0-360°)                                       |     Units displayed in degrees (°)      | Optional, 0°  |
| 18. Enter numeric **Rotate Y** (0-360°)                                       |     Units displayed in degrees (°)      | Optional, 0°  |
| 19. Enter numeric **Rotate Z** (0-360°)                                       |     Units displayed in degrees (°)      | Optional, 0°  |
| 20. Select **Hex** to enable hex color input                                  |     6 digit hex code                    | Optional      |
| 21. Select **Color** for the solid                                            |     OpenSCAD Colors                     | Optional, Silver |
| 22. Enter numeric **Alpha** (color opacity)                                   |       0 - 1                             | Optional, 1   |
| 23. Enter numeric **Layer** (module for the solid)                            |                                         | Optional, 0   |
###### 
###### 
## Setting Inputs for New Solid: Sphere
###### 
| Steps                                                                         | Requirements / Options                  | Default Value |
| ----------------------------------------------------------------------------- |:---------------------------------------:|:-------------:|
| 12. Select a preset for sphere radius                                         |     Screw Size or Screw Type            | Optional      |
| 13. Enter numeric **Radius** (center to outer edge)                           |     Units displayed in mm or inches     | <required>    |
| 14. Enter numeric **X Offset** (start point)                                  |     Units displayed in mm or inches     | Optional, 0   |
| 15. Enter numeric **Y Offset** (start point)                                  |     Units displayed in mm or inches     | Optional, 0   |
| 16. Enter numeric **Z Offset** (start point)                                  |     Units displayed in mm or inches     | Optional, 0   |
| 17. Enter numeric **Rotate X** (0-360°)                                       |     Units displayed in degrees (°)      | Optional, 0°  |
| 18. Enter numeric **Rotate Y** (0-360°)                                       |     Units displayed in degrees (°)      | Optional, 0°  |
| 19. Enter numeric **Rotate Z** (0-360°)                                       |     Units displayed in degrees (°)      | Optional, 0°  |
| 20. Select **Hex** to enable hex color input                                  |       6 digit hex code                  | Optional      |
| 21. Select **Color** for the solid                                            |       OpenSCAD Colors                   | Optional, Silver |
| 22. Enter numeric **Alpha** (color opacity)                                   |       0 - 1                             | Optional, 1   |
| 23. Enter numeric **Layer** (module for the solid)                            |                                         | Optional, 0   |
###### 
###### 
## Setting Inputs for New Solid: Surface
###### 
| Steps                                                                         | Requirements / Options                  | Default Value |
| ----------------------------------------------------------------------------- |:---------------------------------------:|:-------------:|
| 12. Select **Invert** for the image or dat file                               |     Yes or No                           | Optional      |
| 13. Select **Smooth** to save a smoothed image                                |     Yes or No                           | Optional      |
| 14. Select **Center** to center on 0,0,0 axes                                 |     Yes or No                           | Optional      |
| 15. Click **Import File** to browse for a file                                |                                         |               |
| 16. Text box shows the imported file path                                     |     PNG or DAT or BMP                   | <required>    |
| 17. Enter **Scale X** (X axis scaling)                                        |     From 0 - 1                          | 1             |
| 18. Enter **Scale Y** (Y axis scaling)                                        |     From 0 - 1                          | 1             |
| 19. Enter **Scale Z** (Z axis scaling)                                        |     From 0 - 1                          | 1             |
| 20. Enter numeric **X Offset** (start point)                                  |     Units displayed in mm or inches     | Optional, 0   |
| 21. Enter numeric **Y Offset** (start point)                                  |     Units displayed in mm or inches     | Optional, 0   |
| 22. Enter numeric **Z Offset** (start point)                                  |     Units displayed in mm or inches     | Optional, 0   |
| 23. Enter numeric **Rotate X** (0-360°)                                       |     Units displayed in degrees (°)      | Optional, 0°  |
| 24. Enter numeric **Rotate Y** (0-360°)                                       |     Units displayed in degrees (°)      | Optional, 0°  |
| 25. Enter numeric **Rotate Z** (0-360°)                                       |     Units displayed in degrees (°)      | Optional, 0°  |
| 26. Select **Hex** to enable hex color input                                  |       6 digit hex code                  | Optional      |
| 27. Select **Color** for the solid                                            |     OpenSCAD Colors                     | Optional, Silver |
| 28. Enter numeric **Alpha** (color opacity)                                   |       0 - 1                             | Optional, 1   |
| 29. Enter numeric **Layer** (module for the solid)                            |                                         | Optional, 0   |
###### 
###### 
## Setting Inputs for New Solid: Text
###### 
| Steps                                                                         | Requirements / Options                  | Default Value |
| ----------------------------------------------------------------------------- |:---------------------------------------:|:-------------:|
| 12. Text box: enter the text to display                                       |                                         | <required>    |
| 13. Enter numeric **Font Point** (text size)                                  |     Enter in points                     | 10            |
| 14. Set the text **Horizontal Alignment**                                     |     Left, Right, or Center              | Optional, Left |
| 15. Set the text **Vertical Alignment**                                       |     Top, Center, Baseline, or Bottom    | Optional, Baseline |
| 16. Set the text's **Direction**                                              |     L-to-R, R-to-L, T-to-B, B-to-T      | Optional, L-to-R |
| 17. Select the **Font Style** for the text                                    |     Liberation Sans, Serif, or Mono     | Optional, Liberation Sans |
| 18. Enter numeric **X Offset** (start point)                                  |     Units displayed in mm or inches     | Optional, 0   |
| 19. Enter numeric **Y Offset** (start point)                                  |     Units displayed in mm or inches     | Optional, 0   |
| 20. Enter numeric **Z Offset** (start point)                                  |     Units displayed in mm or inches     | Optional, 0   |
| 21. Enter numeric **Rotate X** (0-360°)                                       |     Units displayed in degrees (°)      | Optional, 0°  |
| 22. Enter numeric **Rotate Y** (0-360°)                                       |     Units displayed in degrees (°)      | Optional, 0°  |
| 23. Enter numeric **Rotate Z** (0-360°)                                       |     Units displayed in degrees (°)      | Optional, 0°  |
| 24. Select **Hex** to enable hex color input                                  |       6 digit hex code                  | Optional      |
| 25. Select **Color** for the solid                                            |     OpenSCAD Colors                     | Optional, Silver |
| 26. Enter numeric **Alpha** (color opacity)                                   |       0 - 1                             | Optional, 1   |
| 27. Enter numeric **Layer** (module for the solid)                            |                                         | Optional, 0   |
###### 
###### 
## Object Action Buttons
###### 
| Steps                                                                         | Requirements / Options                  | Default Value |
| ----------------------------------------------------------------------------- |:---------------------------------------:|:-------------:|
| 1. **Create Solid** - save inputs to the object                               | Required settings inputs for solid      |               |
| 2. **Import Object** - load by existing object name                           | Object Name                             |               |
| 3. **Clear Object** - clear inputs, tables, and name                          |                                         |               |
| 4. **Clear Inputs** - clear entered solid inputs                              |                                         |               |
| 5. **View Output** - preview the object in OpenSCAD                           |                                         |               |
| 6. **Remove/Apply Axis** - remove or reapply the axis                         |                                         |               |
| 7. **All Modules** - add saved solids to modules                              |                                         |               |
###### 
###### 
## Optional Object Actions
###### 
| Actions                                                                       | Requirements / Options                  | Default Value |
| ----------------------------------------------------------------------------- |:---------------------------------------:|:-------------:|
| 1. **Copy ?** - copy current solids into view                                 | Yes (Copy Object) or No (Keep Current)  | No            |
| 2. **Render ?** - pre-render before viewing                                   | Yes (Render) or No (Preview Only)       | No            |
| 3. **Export ?** - export rendered object to file                              | STL                                     | No            |
###### 
###### 
## Optional Object Output
###### 
| Actions                                                                       | Requirements / Options                  | Default Value |
| ----------------------------------------------------------------------------- |:---------------------------------------:|:-------------:|
| 17. **Mirror X** flips the image on the X axis                                |     Integers                            | 0             |
| 18. **Mirror Y** flips the image on the Y axis                                |     Integers                            | 0             |
| 19. **Mirror Z** flips the image on the Z axis                                |     Integers                            | 0             |
###### 
###### 
## Solids and Modules Tables Actions
###### 
| Actions                                                                       | Requirements / Options                  | Default Value |
| ----------------------------------------------------------------------------- |:---------------------------------------:|:-------------:|
| 1. **Trash Bin Icon** - remove the selected row                               |       Solids or Modules Table           |               |
| 2. **Clipboard Icon** - show solids used in module                            | Modules Table                           |               |
| 3. **Sorting** - click column headers (shift + click)                         |       Solids or Modules Table           |               |
###### 
###### 
## Generated SCAD Files
###### 
| Files                                   | Usage In Your SCAD File / Description                  | Optional parameters |
| --------------------------------------- |:------------------------------------------------------:|:-------------------:|
| Scad/Axes/custom_axis_name.scad         | use <Axes/axes.scad>; Get_Custom_Axis_Name();  | colorVal, alpha     |
| Scad/Solids/moduleType_name_object.scad | include <object_name_type.scad>;               |                     |
| Scad/Solids/object.scad                 | Main object file for 3D model             |                     |
| Scad/Solids/object.stl                  | Exported STL file for 3D model            |                     |
###### 
###### 
## Other Files
###### 
| Files                                   | Usage In SCAD Files / Description                      | Optional parameters |
| --------------------------------------- |:------------------------------------------------------:|:-------------------:|
| Scad/Images/image_used_in_surface.png            | imported image or bitmap used for a Surface |     |
| Scad/Images/image_used_in_surface_**frmt**.png   | **formatted** image or bitmap used for a Surface |   When format box checked   |