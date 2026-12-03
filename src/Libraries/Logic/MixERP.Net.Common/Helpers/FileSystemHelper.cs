/********************************************************************************
Copyright (C) Binod Nepal, Mix Open Foundation (http://mixof.org).

This file is part of MixERP.

MixERP is free software: you can redistribute it and/or modify
it under the terms of the GNU General Public License as published by
the Free Software Foundation, either version 3 of the License, or
(at your option) any later version.

MixERP is distributed in the hope that it will be useful,
but WITHOUT ANY WARRANTY; without even the implied warranty of
MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
GNU General Public License for more details.

You should have received a copy of the GNU General Public License
along with MixERP.  If not, see <http://www.gnu.org/licenses/>.
***********************************************************************************/

using System;
using System.IO;
using System.IO.Compression;
using System.Security;

namespace MixERP.Net.Common.Helpers
{
    public static class FileSystemHelper
    {
        /// <summary>
        ///     Determines whether the application can write to the directory. Code Access Security does not exist on
        ///     modern .NET, so the check performs a real probe: it creates and deletes a uniquely named temporary file.
        /// </summary>
        public static bool IsDirectoryWritable(string directory)
        {
            if (string.IsNullOrWhiteSpace(directory))
            {
                return false;
            }

            // The argument is a virtual path ("~/x" or "/x"), mapped against the content root as HostingEnvironment.MapPath did.
            string path = CommonConfiguration.MapPath(directory);

            if (!Directory.Exists(path))
            {
                return false;
            }

            string probe = Path.Combine(path, ".mixerp-write-probe-" + Guid.NewGuid().ToString("N") + ".tmp");

            try
            {
                using (FileStream stream = new FileStream(probe, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose))
                {
                    stream.WriteByte(0);
                }

                return true;
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }
            catch (IOException)
            {
                return false;
            }
            catch (SecurityException)
            {
                return false;
            }
            finally
            {
                if (File.Exists(probe))
                {
                    try
                    {
                        File.Delete(probe);
                    }
                    catch (IOException)
                    {
                        // The probe file could not be removed; nothing else to do.
                    }
                    catch (UnauthorizedAccessException)
                    {
                        // The probe file could not be removed; nothing else to do.
                    }
                }
            }
        }

        public static void Unzip(string archive, string destnation)
        {
            ZipFile.ExtractToDirectory(archive, destnation);
        }
    }
}
